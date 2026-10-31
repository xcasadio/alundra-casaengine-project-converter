"""Critic: the Gravity and ZViscosity custom properties of the maps with a magic pot (the pot's 0x98000 launch is clamped to +-(ZViscosity << 8) by the hero's vertical law)."""
import sys, collections
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
POT = [12, 14, 15, 17, 60, 77, 139, 144, 145, 342, 356, 380, 407, 431, 439, 447]
print('launch 0x98000 = %.2f px/tick, minus gravity step, clamped to ZViscosity<<8 (px/tick = ZViscosity/256)' % (0x98000 / 65536))
for mid in POT:
    mp = m.Map(mid)
    cp = mp.tm.get('custom_properties', {})
    g = int(cp.get('Gravity', 0)); z = int(cp.get('ZViscosity', 0))
    print('map %3d Gravity %4d (%.3f px/tick^2)  ZViscosity %5d (terminal %.2f px/tick) launch-after-gravity %.3f px  clamped=%s' % (mid, g, (g << 8) / 65536, z, (z << 8) / 65536, ((0x98000 - (g << 8)) / 65536), (0x98000 - (g << 8)) > (z << 8)))
allv = collections.Counter()
