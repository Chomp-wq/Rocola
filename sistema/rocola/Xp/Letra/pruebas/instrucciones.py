#!/usr/bin/env python3
"""Que el ejecutable no traiga AVX2 ni nada que el A4 no tenga (usa objdump). uso: python3 -I instrucciones.py [ejecutable]"""
import collections, os, re, subprocess, sys
f = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'target', 'release', 'rocola-letra')
solo = re.compile(r'^(vpbroadcast|vbroadcasti128|vpermd|vpermps|vpermq|vpermpd|vgather|vpgather|vinserti128|vextracti128|vperm2i128|vpblendd|vpsllv|vpsrlv|vpsrav|vpmaskmov)')
# tzcnt no cuenta: es «rep bsf», que en cualquier procesador sin BMI1 hace bsf (y el A4 tiene BMI1)
bmi = re.compile(r'^(andn|bextr|blsi|blsr|blsmsk|bzhi|mulx|pdep|pext|rorx|sarx|shlx|shrx|lzcnt|vfmadd[a-z]{2}(ps|pd) .*%.*,%.*,%.*,%|blcfill|blci|blcic|blcmsk|blcs|blsfill|blsic|t1mskc|tzmsk)$')
mal, total, ymm, fma = collections.Counter(), 0, 0, 0
p = subprocess.Popen(['objdump', '-d', '--no-show-raw-insn', f], stdout=subprocess.PIPE, text=True)
for l in p.stdout:
    m = re.match(r'^\s+[0-9a-f]+:\s+(\S+)\s*(.*)', l)
    if not m:
        continue
    op, a = m.groups()
    total += 1
    ymm += '%ymm' in a
    fma += op.startswith(('vfmadd', 'vfnmadd', 'vfmsub'))
    if solo.match(op) or bmi.match(op) or (op.startswith('vp') and '%ymm' in a and not op.startswith(('vperm2f128', 'vpermil', 'vptest'))) \
       or (op in ('vbroadcastss', 'vbroadcastsd') and re.match(r'\s*%xmm', a)) or '%zmm' in a:
        mal[op] += 1
if not total:   # (sin ejecutable, objdump no da nada: que no diga «NINGUNA»)
    print('MAL: no hubo instrucciones que mirar en', f)
    sys.exit(1)
print('instrucciones', total, 'con ymm', ymm, 'fma', fma, 'de mas:', dict(mal) or 'NINGUNA')
sys.exit(1 if mal else 0)
