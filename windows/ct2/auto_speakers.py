#!/usr/bin/env python3
# SPDX-License-Identifier: AGPL-3.0-only
"""PS5 PCM -> yerel VAD -> otomatik konuşmacı izi -> kısa WAV ses örnekleri.

Windows uygulaması bu işleyiciyi kendi gömülü Python'uyla başlatır. Girdi stdin:
12 byte little-endian (PCM byte sayısı, kanal sayısı, Hz), ardından PCM16 interleaved.
Çıktı satırları günlük içindir. İnternet/mikrofon kullanmaz, oyun sesinin tamamını
saklamaz. Sadece en az 4 saniye konuşma bulduğu, otomatik etiketlenen kişilerin
örneklerini %LOCALAPPDATA%/CouchSubs/character-voices altına yazar.

VAD ve embedding API'si k2-fsa/sherpa-onnx'un resmi
speaker-identification-with-vad-dynamic.py örneğine dayanır (Apache-2.0).
"""

from __future__ import annotations

import argparse
import audioop  # Gömülü Python 3.12'de var; 3.13+'te kaldırıldı.
import hashlib
import io
import json
import os
from pathlib import Path
import struct
import sys
import wave

SAMPLE_RATE = 16000
MIN_SPEECH_SECONDS = 1.0
MIN_PROFILE_SECONDS = 4.0
MAX_PROFILE_SECONDS = 12.0
MAX_SPEAKERS = 48
THRESHOLD = 0.4


def pcm16_mono(data: bytes, channels: int, rate: int, state: object):
    """Stereo/mono PCM16'yı bellekte 16 kHz mono PCM16'ya çevir; state akış boyunca kalır."""
    if channels not in (1, 2) or rate < 8000 or rate > 48000 or len(data) % (channels * 2):
        raise ValueError("Geçersiz PCM ses biçimi")
    if channels == 2:
        data = audioop.tomono(data, 2, 0.5, 0.5)
    if rate != SAMPLE_RATE:
        data, state = audioop.ratecv(data, 2, 1, rate, SAMPLE_RATE, state)
    return data, state


def wav_bytes(pcm: bytes) -> bytes:
    if not pcm or len(pcm) % 2:
        raise ValueError("PCM16 örneği boş ya da hizasız")
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(pcm)
    return buffer.getvalue()


def read_packet(source):
    header = source.read(12)
    if not header:
        return None
    if len(header) != 12:
        raise EOFError("Eksik ses paketi başlığı")
    length, channels, rate = struct.unpack("<III", header)
    if length == 0 or length > 32768 or channels not in (1, 2) or not 8000 <= rate <= 48000:
        raise ValueError("Beklenmeyen ses paketi")
    if length % (channels * 2):
        raise ValueError("Hatalı PCM hizası")
    payload = source.read(length)
    if len(payload) != length:
        raise EOFError("Eksik PCM paketi")
    return payload, channels, rate


class Profiles:
    """Kalıcı otomatik etiketler ve en çok 48 kısa ses örneği."""

    def __init__(self, folder: Path, manager, numpy, embedding_dim: int):
        self.folder = folder
        self.manager = manager
        self.numpy = numpy
        self.entries: dict[str, dict] = {}
        self.pending: dict[str, list] = {}
        self.pending_lengths: dict[str, int] = {}
        self.folder.mkdir(parents=True, exist_ok=True)
        self.manifest = self.folder / "auto-speakers.json"
        if self.manifest.exists():
            try:
                old = json.loads(self.manifest.read_text(encoding="utf-8"))
                for name, profile in old.get("speakers", {}).items():
                    if (len(self.entries) >= MAX_SPEAKERS
                            or not name.startswith("AUTO_")
                            or not isinstance(profile.get("embedding"), list)
                            or not isinstance(profile.get("sample"), str)):
                        continue
                    sample = profile["sample"]
                    if (len(sample) != 68 or not sample.endswith(".wav")
                            or any(char not in "0123456789abcdef" for char in sample[:64])
                            or not (self.folder / sample).is_file()):
                        continue
                    vec = numpy.asarray(profile["embedding"], dtype=numpy.float32)
                    if len(vec) == embedding_dim and numpy.isfinite(vec).all() and manager.add(name, vec):
                        self.entries[name] = profile
            except (ValueError, TypeError, OSError, json.JSONDecodeError):
                print("Eski konuşmacı kaydı okunamadı; yeni profiller oluşturulacak.", flush=True)

    def choose(self, embedding):
        name = self.manager.search(embedding, threshold=THRESHOLD)
        if name:
            return name
        if len(self.entries) >= MAX_SPEAKERS:
            return None
        serial = 1
        while f"AUTO_{serial:03d}" in self.entries:
            serial += 1
        name = f"AUTO_{serial:03d}"
        if not self.manager.add(name, embedding):
            return None
        self.entries[name] = {"sample": "", "embedding": embedding.tolist(), "seconds": 0}
        print(f"Yeni konuşmacı tespit edildi: {name}", flush=True)
        return name

    def accept(self, name, speech):
        if name is None or self.entries[name]["sample"]:
            return
        # Müzikli/ses efektli konuşmalar model tarafından temizlenmiş sayılmaz.
        remaining = int(MAX_PROFILE_SECONDS * SAMPLE_RATE) - self.pending_lengths.get(name, 0)
        if remaining <= 0:
            return
        trimmed = speech[:remaining]
        self.pending.setdefault(name, []).append(trimmed)
        total = self.pending_lengths.get(name, 0) + len(trimmed)
        self.pending_lengths[name] = total
        if total < int(MIN_PROFILE_SECONDS * SAMPLE_RATE):
            return

        combined = self.numpy.concatenate(self.pending.pop(name))
        self.pending_lengths.pop(name, None)
        pcm = (self.numpy.clip(combined, -1, 1) * 32767).astype("<i2").tobytes()
        audio = wav_bytes(pcm)
        filename = hashlib.sha256(audio).hexdigest() + ".wav"
        target = self.folder / filename
        if not target.exists():
            temp = self.folder / (filename + ".tmp")
            temp.write_bytes(audio)
            os.replace(temp, target)
        self.entries[name]["sample"] = filename
        self.entries[name]["seconds"] = round(len(combined) / SAMPLE_RATE, 2)
        self.save()
        print(f"Ses örneği hazır: {name} ({self.entries[name]['seconds']} sn) -> {target}", flush=True)

    def save(self):
        payload = {"version": 1, "speakers": self.entries}
        temporary = self.manifest.with_suffix(".json.tmp")
        temporary.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")
        os.replace(temporary, self.manifest)


def run(args):
    import numpy as np
    import sherpa_onnx

    extractor_config = sherpa_onnx.SpeakerEmbeddingExtractorConfig(
        model=args.embedding, num_threads=1, provider="cpu")
    if not extractor_config.validate():
        raise RuntimeError("Konuşmacı modeli yüklenemedi")
    extractor = sherpa_onnx.SpeakerEmbeddingExtractor(extractor_config)
    manager = sherpa_onnx.SpeakerEmbeddingManager(extractor.dim)
    profiles = Profiles(Path(args.voices), manager, np, extractor.dim)

    config = sherpa_onnx.VadModelConfig()
    config.silero_vad.model = args.vad
    config.silero_vad.min_silence_duration = 0.35
    config.silero_vad.min_speech_duration = MIN_SPEECH_SECONDS
    config.sample_rate = SAMPLE_RATE
    vad = sherpa_onnx.VoiceActivityDetector(config, buffer_size_in_seconds=30)
    if args.check_models:
        print(f"VAD ve konuşmacı modeli çalışıyor ({extractor.dim} boyut).", flush=True)
        return
    window = config.silero_vad.window_size
    sample_buffer = np.zeros(0, dtype=np.float32)
    resample_state = None
    print("Konuşmacı izleyici hazır; PS5 oyun konuşmalarını bekliyor.", flush=True)

    while True:
        packet = read_packet(sys.stdin.buffer)
        if packet is None:
            break
        data, channels, rate = packet
        converted, resample_state = pcm16_mono(data, channels, rate, resample_state)
        sample_buffer = np.concatenate((sample_buffer, np.frombuffer(converted, dtype="<i2").astype(np.float32) / 32768))
        while len(sample_buffer) >= window:
            vad.accept_waveform(sample_buffer[:window])
            sample_buffer = sample_buffer[window:]
        while not vad.empty():
            speech = np.asarray(vad.front.samples, dtype=np.float32).copy()
            vad.pop()
            if len(speech) < int(MIN_SPEECH_SECONDS * SAMPLE_RATE):
                continue
            if len(speech) > 16 * SAMPLE_RATE:
                speech = speech[:16 * SAMPLE_RATE]
            stream = extractor.create_stream()
            stream.accept_waveform(sample_rate=SAMPLE_RATE, waveform=speech)
            stream.input_finished()
            if not extractor.is_ready(stream):
                continue
            embedding = np.asarray(extractor.compute(stream), dtype=np.float32)
            if len(embedding) != extractor.dim:
                continue
            profiles.accept(profiles.choose(embedding), speech)


def self_test():
    from io import BytesIO
    from tempfile import TemporaryDirectory
    import numpy as np
    pcm = b"\x01\x00\x02\x00" * 320
    result, _ = pcm16_mono(pcm, 2, 48000, None)
    assert 200 <= len(result) <= 500, len(result)
    assert wav_bytes(result)[:4] == b"RIFF"
    packet = struct.pack("<III", len(pcm), 2, 48000) + pcm
    assert read_packet(BytesIO(packet)) == (pcm, 2, 48000)
    assert read_packet(BytesIO()) is None
    try:
        read_packet(BytesIO(struct.pack("<III", 50000, 2, 48000)))
        raise AssertionError("Büyük paket engellenmedi")
    except ValueError:
        pass

    class FakeManager:
        def __init__(self):
            self.embeddings = {}

        def search(self, embedding, threshold):
            for name, vector in self.embeddings.items():
                if float(np.dot(vector, embedding)) >= threshold:
                    return name
            return ""

        def add(self, name, vector):
            self.embeddings[name] = vector
            return True

    with TemporaryDirectory() as directory:
        registry = Profiles(Path(directory), FakeManager(), np, 2)
        alice = registry.choose(np.array([1.0, 0.0], dtype=np.float32))
        assert alice == "AUTO_001"
        assert registry.choose(np.array([0.98, 0.02], dtype=np.float32)) == alice
        bob = registry.choose(np.array([0.0, 1.0], dtype=np.float32))
        assert bob == "AUTO_002"
        registry.accept(alice, np.full(SAMPLE_RATE * 2, 0.1, dtype=np.float32))
        assert not list(Path(directory).glob("*.wav"))
        registry.accept(alice, np.full(SAMPLE_RATE * 3, 0.1, dtype=np.float32))
        saved = list(Path(directory).glob("*.wav"))
        assert len(saved) == 1
        with wave.open(str(saved[0]), "rb") as ready:
            assert ready.getframerate() == SAMPLE_RATE and ready.getnframes() == SAMPLE_RATE * 5
        restored = Profiles(Path(directory), FakeManager(), np, 2)
        assert restored.choose(np.array([1.0, 0.0], dtype=np.float32)) == alice
        assert restored.entries[alice]["sample"] == saved[0].name
    print("Otomatik konuşmacı testleri geçti.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--vad")
    parser.add_argument("--embedding")
    parser.add_argument("--voices")
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--check-models", action="store_true")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    elif all((args.vad, args.embedding, args.voices)):
        try:
            run(args)
        except Exception as error:
            print(f"Konuşmacı işleyicisi hatası: {type(error).__name__}: {error}", file=sys.stderr, flush=True)
            sys.exit(1)
    else:
        parser.error("--vad, --embedding ve --voices zorunlu")
