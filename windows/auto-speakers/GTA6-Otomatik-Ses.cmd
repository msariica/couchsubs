@echo off
rem PS5 yerel konusmaci algilama denemesi - ses internete gonderilmez.
set "COUCHSUBS_AUTO_SPEAKERS=1"
set "COUCHSUBS_AUDIO_PROBE=0"
start "" "%~dp0CouchSubs.exe"
