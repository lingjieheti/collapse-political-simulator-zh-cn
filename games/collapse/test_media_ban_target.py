import os
from pathlib import Path
import subprocess
import tempfile
import unittest


SOURCE = Path(__file__).resolve().parent


@unittest.skipUnless(os.name == "nt", "Uses the Windows framework compiler")
class MediaBanTargetTests(unittest.TestCase):
    def test_all_targets_and_pending_saves(self):
        csc = Path(os.environ["SystemRoot"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
        with tempfile.TemporaryDirectory() as folder:
            stub = Path(folder) / "QueueTests.cs"
            stub.write_text("""
using System;
internal sealed class GameState {
    public int party;
    public int[] somethings = new int[1000];
}
internal static class QueueTests {
    static void Main() {
        foreach (int player in new[] {0, 3, 6}) {
            var state = new GameState {party = player};
            for (int id = 0; id < 7; id++) {
                int stored = MediaBanTarget.Encode(id);
                if (stored != (id == 0 ? 7 : id)) throw new Exception("save compatibility");
                state.somethings[404] = stored;
                state.somethings[403] = 3;
                if (MediaBanTarget.Consume(state) != id || state.somethings[404] != 0 ||
                    state.somethings[403] != 3) throw new Exception("AI order lifecycle");
            }
        }
    }
}
""", encoding="utf8")
            exe = Path(folder) / "QueueTests.exe"
            subprocess.run([str(csc), "/nologo", "/out:" + str(exe), str(stub),
                            str(SOURCE / "MediaBanTarget.cs")], check=True, timeout=30)
            subprocess.run([str(exe)], check=True, timeout=30)
