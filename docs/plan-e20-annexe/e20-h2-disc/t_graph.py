"""Map graph from the Portals of each map plus the 'Change map' opcode (0x53, first operand = destination?) of the programs.
Prints the shortest chains from map 389 (the start of a new game, plan 'Intro') to the sand maps and to the map holding the cape chest (402).  Read-only."""
import sys, os, json, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
names = corpus.names()
edges = collections.defaultdict(set)   # a -> {(b, kind)}
for mid in corpus.map_ids():
    d = corpus.load_map(mid)
    for p in (d['Info'].get('Portals') or []):
        if p and p.get('DestMapId') not in (None, 0xFFFF, 65535) and (p.get('X1') or p.get('Y1') or p.get('X2') or p.get('Y2') or p.get('DestMapId')):
            edges[mid].add((p['DestMapId'], 'portal'))
    for t, i, s, e, codes in corpus.programs(mid, d):
        for pc, op, ops in corpus.decode(codes, s, e):
            if op == 0x53:
                dest = ops[0] | (ops[1] << 8)
                edges[mid].add((dest, 'op53'))
# BFS from 389 over any edge
def bfs(src):
    dist = {src: 0}; par = {}
    q = collections.deque([src])
    while q:
        a = q.popleft()
        for b, k in sorted(edges[a]):
            if b not in dist and b in names:
                dist[b] = dist[a] + 1; par[b] = (a, k); q.append(b)
    return dist, par
dist, par = bfs(389)
def chain(b):
    out = [b]
    while out[-1] in par:
        out.append(par[out[-1]][0])
    return list(reversed(out))
census = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))
print("maps reachable from 389 by portals + op53:", len(dist), "of", len(names))
for k in sorted(int(x) for x in census):
    if k in dist:
        print("slope-3 map %d (%s): distance %d via %s" % (k, names.get(k), dist[k], ' > '.join('%d' % x for x in chain(k))))
    else:
        print("slope-3 map %d (%s): NOT reachable from 389 by portals/op53" % (k, names.get(k)))
print("402 chain names:", [names.get(x) for x in chain(402)] if 402 in dist else None)
print("\nin-edges of 402:", sorted((a, k) for a in edges for (b, k) in edges[a] if b == 402))
print("in-edges of 400:", sorted((a, k) for a in edges for (b, k) in edges[a] if b == 400))
print("out-edges of 402:", sorted(edges[402]))
