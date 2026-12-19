from pathlib import Path
import tree_sitter_c_sharp
from tree_sitter import Language, Parser

parser = Parser(Language(tree_sitter_c_sharp.language()))
scripts = list(Path("Assets").rglob("*.cs"))
if not scripts:
    raise SystemExit("No C# scripts found")

errors = []
for script in scripts:
    tree = parser.parse(script.read_bytes())
    nodes = [tree.root_node]
    while nodes:
        node = nodes.pop()
        if node.type == "ERROR" or node.is_missing:
            errors.append(f"{script}:{node.start_point[0] + 1}: C# parse error ({node.type})")
        nodes.extend(node.children)
if errors:
    raise SystemExit("\n".join(errors))
print(f"C_SHARP_SYNTAX_OK: parsed {len(scripts)} scripts")
