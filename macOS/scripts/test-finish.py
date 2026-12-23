"""Prepare an isolated one-move finish. Quit the playtest copy first."""
from pathlib import Path
import json

folder = Path.home() / "Library/Application Support/Solitaire.FreeCell"
folder.mkdir(exist_ok=True, parents=True)
file = folder / "playtest.json"
history = json.loads(file.read_text())["history"] if file.exists() else []
board = dict(columns=[[dict(id=51)]] + [[] for _ in range(7)],
             cells=[None]*4, homes=[13,13,13,12])
file.write_text(json.dumps(dict(board=board, seconds=125, deal=42, history=history,
                                hints=1, undos=0, moves=51, automatic=True, past=[], future=[])))
