#!/bin/bash
# Właściciel 19.12 09:30: do północy max 2 procesy Codex, od 00:00 15 non stop.
cd /c/Users/matma/Documents/Claude/kamion
until [ "$(date +%Y%m%d)" -ge 20261220 ]; do sleep 60; done
echo 15 > artifacts/lead-s25/max.txt; echo "$(date +%T) max-switch: limit 15 procesów" >> artifacts/lead-s25/queue-runner.log
