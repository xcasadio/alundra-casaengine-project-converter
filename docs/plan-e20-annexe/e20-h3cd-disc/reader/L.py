"""Launcher: python -I L.py <script-dir> <script.py> [args...]
-I ignores PYTHONPATH and the script directory, so the script directory and the user site (capstone) are added here, explicitly."""
import sys, os, runpy
d = os.path.abspath(sys.argv[1])
script = sys.argv[2]
sys.path[:0] = [d, r'C:\Users\casad\AppData\Roaming\Python\Python314\site-packages']
os.chdir(d)
sys.argv = [script] + sys.argv[3:]
sys.stdout.reconfigure(encoding='utf-8')
runpy.run_path(os.path.join(d, script), run_name='__main__')
