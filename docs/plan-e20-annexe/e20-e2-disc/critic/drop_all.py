import sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import dust_probe as D
S = D.scenarios()
res, lines = D.run_scenario(S['drop2'], show=lambda t, ev, d: 86 <= t <= 104)
print('\n'.join(l[:200] for l in lines))
