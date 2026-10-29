import sys,time
sys.path.insert(0,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/h4o")
import fire1_lib as L
t0=time.time()
res=L.run(ticks=260,item=0x32)
print('time',time.time()-t0)
L.dump(res,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/quick1.txt")
print(len(res['rows']), res['uninit'][:5])
