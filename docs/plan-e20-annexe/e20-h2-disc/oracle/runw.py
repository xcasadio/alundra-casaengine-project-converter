import sys, runpy, os
sys.path.insert(0, r'C:\Users\casad\AppData\Roaming\Python\Python314\site-packages')
here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
target = sys.argv[1]
sys.argv = sys.argv[1:]
runpy.run_path(os.path.join(here, target), run_name='__main__')
