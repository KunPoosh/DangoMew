from pathlib import Path
import re

# ===== 配置区 =====
ROOT_DIR = Path(".") / "Assets"
OUTPUT_FILE = "Assets结构.txt"

IGNORE_DIRS = {
    ".git",
    ".vs",
    ".idea",
    ".cursor",
    ".dotnet-cli",
    "__pycache__",
    "Library",
    "Logs",
    "Obj",
    "Packages",
    "ProjectSettings",
    "Temp",
    "UserSettings",
}

# 精确忽略路径（Unity自带资源等）
IGNORE_PATHS = {
    "Assets/TextMesh Pro",
}

# 文件黑名单
IGNORE_FILE_NAMES = {
    ".DS_Store",
    "Thumbs.db",
    "desktop.ini",
}

IGNORE_SUFFIXES = {
    ".meta",
    ".pyc",
    ".pyo",
    ".tmp",
    ".log",
}

# 显示空目录
SHOW_EMPTY_DIRS = True

TYPE_PATTERN = re.compile(
    r'^\s*(?:public|internal|protected|private|abstract|sealed|static|partial\s+)*\s*'
    r'(class|interface|enum|struct)\s+([A-Za-z_][A-Za-z0-9_]*)',
    re.MULTILINE
)


def should_ignore(path: Path) -> bool:
    # 忽略指定完整路径
    path_str = path.as_posix()
    for ignore in IGNORE_PATHS:
        if path_str.startswith(ignore):
            return True

    # 忽略目录
    if any(part in IGNORE_DIRS for part in path.parts):
        return True

    # 忽略文件名
    if path.is_file() and path.name in IGNORE_FILE_NAMES:
        return True

    # 忽略后缀
    if path.is_file() and path.suffix.lower() in IGNORE_SUFFIXES:
        return True

    return False


def build_tree(root: Path):
    tree = {"dirs": {}, "files": []}

    if not root.exists():
        raise FileNotFoundError(f"目录不存在: {root.resolve()}")

    entries = sorted(
        root.iterdir(),
        key=lambda p: (p.is_file(), p.name.lower())
    )

    for entry in entries:
        if should_ignore(entry):
            continue

        if entry.is_dir():
            subtree = build_tree(entry)

            # 显示空目录
            if subtree["dirs"] or subtree["files"] or SHOW_EMPTY_DIRS:
                tree["dirs"][entry.name] = subtree

        elif entry.is_file():
            tree["files"].append(entry.name)

    return tree


def render_tree(name: str, node: dict, prefix: str = "") -> list[str]:
    lines = [name]
    children = []

    for dir_name, subtree in node["dirs"].items():
        children.append(("dir", dir_name, subtree))

    for file_name in node["files"]:
        children.append(("file", file_name, None))

    total = len(children)

    for i, (kind, child_name, subtree) in enumerate(children):
        is_last = i == total - 1
        branch = "└─ " if is_last else "├─ "
        next_prefix = prefix + ("   " if is_last else "│  ")

        if kind == "dir":
            lines.append(prefix + branch + child_name)
            lines.extend(render_tree_children(subtree, next_prefix))
        else:
            lines.append(prefix + branch + child_name)

    return lines


def render_tree_children(node: dict, prefix: str) -> list[str]:
    lines = []
    children = []

    for dir_name, subtree in node["dirs"].items():
        children.append(("dir", dir_name, subtree))

    for file_name in node["files"]:
        children.append(("file", file_name, None))

    total = len(children)

    for i, (kind, child_name, subtree) in enumerate(children):
        is_last = i == total - 1
        branch = "└─ " if is_last else "├─ "
        next_prefix = prefix + ("   " if is_last else "│  ")

        if kind == "dir":
            lines.append(prefix + branch + child_name)
            lines.extend(render_tree_children(subtree, next_prefix))
        else:
            lines.append(prefix + branch + child_name)

    return lines


def count_all_files(node: dict) -> int:
    count = len(node["files"])
    for subtree in node["dirs"].values():
        count += count_all_files(subtree)
    return count


def scan_cs_files(root: Path) -> list[Path]:
    return sorted(
        [
            p for p in root.rglob("*.cs")
            if not should_ignore(p)
        ],
        key=lambda p: str(p).lower()
    )


def extract_types(cs_file: Path) -> list[str]:
    try:
        text = cs_file.read_text(encoding="utf-8")
    except UnicodeDecodeError:
        try:
            text = cs_file.read_text(encoding="utf-8-sig")
        except UnicodeDecodeError:
            text = cs_file.read_text(encoding="gbk", errors="ignore")

    matches = TYPE_PATTERN.findall(text)
    result = []
    for kind, name in matches:
        result.append(f"{kind} {name}")
    return result


def main():
    tree = build_tree(ROOT_DIR)
    lines = render_tree(ROOT_DIR.name, tree)

    total_files = count_all_files(tree)
    cs_files = scan_cs_files(ROOT_DIR)
    total_cs = len(cs_files)

    summary_lines = ["", "[Types Summary]"]

    for cs_file in cs_files:
        rel_path = cs_file.relative_to(ROOT_DIR.parent).as_posix()
        types_found = extract_types(cs_file)
        if types_found:
            summary_lines.append(f"{rel_path} -> {', '.join(types_found)}")
        else:
            summary_lines.append(f"{rel_path} -> (未识别到类型定义)")

    header = [
        f"# Auto-generated from: {ROOT_DIR.resolve()}",
        f"# Total files: {total_files}",
        f"# Total .cs files: {total_cs}",
        "",
    ]

    content = "\n".join(header + lines + summary_lines)

    with open(OUTPUT_FILE, "w", encoding="utf-8") as f:
        f.write(content)

    print(f"已生成: {OUTPUT_FILE}")
    print(f"共发现文件: {total_files}")
    print(f"其中 .cs 文件: {total_cs}")


if __name__ == "__main__":
    main()