import { isWalkable, neighbors4, type TownMap, type Vec2 } from "@neuralis/shared";

interface Node {
  x: number;
  y: number;
  g: number;
  f: number;
  parent: Node | null;
}

function key(x: number, y: number): string {
  return `${x},${y}`;
}

export function findPath(map: TownMap, start: Vec2, goal: Vec2): Vec2[] {
  if (start.x === goal.x && start.y === goal.y) return [];
  if (!isWalkable(map, start.x, start.y) || !isWalkable(map, goal.x, goal.y)) return [];

  const open: Node[] = [];
  const openAt = new Map<string, Node>();
  const closed = new Set<string>();

  const startNode: Node = {
    x: start.x,
    y: start.y,
    g: 0,
    f: heuristic(start, goal),
    parent: null,
  };
  open.push(startNode);
  openAt.set(key(start.x, start.y), startNode);

  while (open.length > 0) {
    let bestI = 0;
    for (let i = 1; i < open.length; i++) {
      if ((open[i]?.f ?? Infinity) < (open[bestI]?.f ?? Infinity)) bestI = i;
    }
    const current = open.splice(bestI, 1)[0];
    if (!current) break;
    openAt.delete(key(current.x, current.y));
    closed.add(key(current.x, current.y));

    if (current.x === goal.x && current.y === goal.y) {
      return reconstruct(current);
    }

    for (const n of neighbors4(current)) {
      if (!isWalkable(map, n.x, n.y)) continue;
      const k = key(n.x, n.y);
      if (closed.has(k)) continue;
      const g = current.g + 1;
      const existing = openAt.get(k);
      if (existing && g >= existing.g) continue;
      const node: Node = {
        x: n.x,
        y: n.y,
        g,
        f: g + heuristic(n, goal),
        parent: current,
      };
      if (existing) {
        existing.g = g;
        existing.f = node.f;
        existing.parent = current;
      } else {
        open.push(node);
        openAt.set(k, node);
      }
    }
  }

  return [];
}

function heuristic(a: Vec2, b: Vec2): number {
  return Math.abs(a.x - b.x) + Math.abs(a.y - b.y);
}

function reconstruct(end: Node): Vec2[] {
  const path: Vec2[] = [];
  let n: Node | null = end;
  while (n) {
    path.push({ x: n.x, y: n.y });
    n = n.parent;
  }
  path.reverse();
  if (path.length > 0) path.shift();
  return path;
}
