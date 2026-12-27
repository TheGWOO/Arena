"""Check a committed local game revision and stage a new static wiki only when it changed."""
import argparse
import io
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import zipfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WIKI = HERE.relative_to(ROOT).as_posix()
GAME_INPUTS = (
	"Directory.Build.props", "global.json", "src/Arena.Core", "tools/synergy/Mechanisms.cs",
	"tools/situations", "tools/export.ps1",
	"game/content", "game/scripts/Fx/Art.cs", "game/scripts/Fx/Prints.cs", "game/scripts/View/Keywords.cs",
	"game/art/blocks", "game/art/portraits", "game/art/sprites/hero.png", "game/art/sprites/brute.png",
)


def git(*args):
	return subprocess.check_output(["git", *args], cwd=ROOT)


def extract(commit, paths, dest):
	data = git("archive", "--format=zip", commit, "--", *paths)
	with zipfile.ZipFile(io.BytesIO(data)) as snapshot:
		snapshot.extractall(dest)


def files(directory):
	# A Windows checkout may have converted the HTML to CRLF.
	return {path.relative_to(directory).as_posix():
		path.read_text(encoding="utf-8") if path.suffix == ".html" else path.read_bytes()
		for path in directory.rglob("*") if path.is_file()}


def stage(ref, live, target):
	if not (live / "index.html").is_file() or target.exists():
		raise ValueError("Compare against an existing dist and choose a new output directory")
	if git("status", "--porcelain", "--", WIKI).strip():
		raise ValueError("The wiki has local changes. Review them before refreshing.")
	game, wiki = (git("rev-parse", "--verify", "--end-of-options", rev + "^{commit}").decode().strip()
		for rev in (ref, "HEAD"))
	print(f"Game {game} / wiki {wiki}", flush=True)
	work = ROOT / "build"
	work.mkdir(exist_ok=True)
	with tempfile.TemporaryDirectory(dir=work) as temp:
		root = Path(temp)
		extract(game, GAME_INPUTS, root)
		extract(wiki, [WIKI], root)
		python = [sys.executable, "-B", "-X", "utf8"]
		subprocess.run([*python, "-m", "unittest", "discover", "-s", WIKI], cwd=root, check=True)
		subprocess.run([*python, f"{WIKI}/build.py", "--web", "dist"], cwd=root, check=True)
		candidate = root / "dist"
		before, after = files(live), files(candidate)
		changed = sorted(k for k in before.keys() | after.keys() if before.get(k) != after.get(k))
		if not changed:
			print("Unchanged")
			return
		shutil.copytree(candidate, target)
		print(f"Staged {target} with changes in {', '.join(changed)}")


if __name__ == "__main__":
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("--ref", required=True, help="Local playtest branch or reviewed game commit")
	parser.add_argument("--compare", required=True, type=Path, help="Current private Site dist")
	parser.add_argument("target", type=Path, help="New candidate directory outside the Site checkout")
	args = parser.parse_args()
	stage(args.ref, args.compare, args.target)
