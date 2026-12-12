from pathlib import Path
src=Path('tools/worldgen/qa/route_obstacles.py').resolve()
__file__=str(src)
exec(compile(src.read_text(encoding='utf-8').replace('miss += 1','print("MISS",len(zs),p); miss += 1'),str(src),'exec'))
