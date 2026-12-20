#!/bin/bash
# uso: esperar.sh run_id  (hasta ~9 min)
for i in $(seq 1 18); do s=$(gh api repos/FREED000ME/mi-juego/actions/runs/$1 -q '.status+" "+(.conclusion//"")' 2>&1); case "$s" in completed*) break;; esac; sleep 29; done; echo "$s"
case "$s" in *failure*) J=$(gh api repos/FREED000ME/mi-juego/actions/runs/$1/jobs -q '.jobs[0].id'); gh api repos/FREED000ME/mi-juego/actions/jobs/$J/logs > /tmp/log.txt 2>/tmp/logerr.txt; wc -l /tmp/log.txt; grep -E "error CS|\[Forja3D\]|ERROR|Exception" /tmp/log.txt | sed 's/^[^ ]* //' | sort -u | head -60;; esac
