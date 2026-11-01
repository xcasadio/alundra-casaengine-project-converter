# T0c (r5) - the phase 2 of the reload on the axis of K

old: `h3e1/t0/replay/keys/reload_nopick_reload_phase2.tsv` (396 rows) ; header: # phase 2 of m10_reload_nopick.py reload, hero (156, 440) right, K=246
new: `h3e0b/keys/m10-reload/reload_nopick_reload_phase2.tsv` (395 rows) ; header: # phase 2 of m10_reload_nopick.py reload, hero (156, 440) right, K=245
K: old 246, new 245

cells compared (every column but t and K): 8295 ; differing cells: 1
   ('pre', 4, 'bst', '1', '2')
every differing cell is the bomb status at tick 4, 1 -> 2: True
new phase 2: Alundra leaves x=88.97 : first tick with hx != the hx of K: 325
  = K + 80
new phase 2: money first non-zero at tick 353 = K + 108
last tick of the new phase 2: 395 = K + 150

new phase 2 against the new dep_wb_east_156.tsv, row by row, all columns but t and K: rows compared 395, differing rows 46
first differing tick 325 (K + 80), last 370 (K + 125)
  t 325: [('hx', '90.19', '88.97'), ('hanim', '1', '0'), ('htarg', '1', '0')]
  t 326: [('hx', '92.62', '90.19')]
  t 327: [('hx', '95.06', '92.62')]
  t 328: [('hx', '97.50', '95.06')]
