#!/bin/bash
# uso: compilar.sh "mensaje" version   -> commit, push, compila, espera (hasta ~9 min) y baja fotos
cd /home/claude/chatarra-celeste; git add -A; git commit -qm "$1"; git push -q 2>&1 | tail -1
gh api -X POST repos/FREED000ME/mi-juego/actions/workflows/compilar-apk.yml/dispatches -f ref=chatarra-celeste -f "inputs[nombre_app]=Chatarra Celeste" -f "inputs[version]=$2" -f "inputs[formato]=apk"; sleep 9
set -- $(gh api "repos/FREED000ME/mi-juego/actions/runs?branch=chatarra-celeste&per_page=1" -q '.workflow_runs[0]|"\(.id) \(.run_number)"'); echo "run $1 num $2"; herramientas/esperar.sh $1 | cut -c1-300
gh api repos/FREED000ME/mi-juego/releases/tags/apk-$2 -q .id >/dev/null 2>&1 && herramientas/fotos.sh $2 | grep -E 'apk|mundo [0-9] piloto|no mejor|rror|xception|FALLO| at |^[0-9]'
