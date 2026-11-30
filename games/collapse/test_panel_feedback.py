"""Run the UI methods with captured Unity wrap results; no Steam install required."""
from pathlib import Path
import os
import re
import subprocess
import tempfile
import unittest


HERE = Path(__file__).resolve().parent


def method(file, name):
    source = (HERE / file).read_text(encoding="utf-8-sig")
    match = re.search(r"^    (?:public )?static \w+ " + name + r"\(.*?^    \}", source, re.M | re.S)
    if not match:
        raise AssertionError(name)
    return match.group()


class PanelFeedbackTests(unittest.TestCase):
    @unittest.skipUnless(os.name == "nt", "Windows .NET Framework compiler required")
    def test_numbers_and_research_repaint(self):
        # The test supplies native Perenos output at the moment a hard wrap
        # bisects a token. The installed Unity integration also measures the
        # geometry after Perenos redraws the revised text.
        parts = [method("MapPanelTooltip.cs", name) for name in
                 ("PanelNumberStart", "PanelPlaceNameStart", "WrapPanelNumbers")]
        parts.append(method("ResearchActionFeedback.cs", "ApplyResearchAvailability"))
        csc = Path(os.environ["SystemRoot"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
        with tempfile.TemporaryDirectory() as temp:
            exe = Path(temp) / "PanelFeedback.exe"
            cs = Path(temp) / "cases.cs"
            cs.write_text(PREFIX + "\n".join(parts) + CASES, encoding="utf-8")
            subprocess.run([csc, "/nologo", "/codepage:65001", "/out:" + str(exe), cs], check=True)
            subprocess.run([exe], check=True, timeout=15)


PREFIX = r'''
using System;
class Font {}
class Scene { public int buildIndex; }
class GameObject { public Scene scene = new Scene(); }
class PanelSource {
    public GameObject gameObject = new GameObject();
    public static implicit operator bool(PanelSource source) { return source != null; }
}
class Label { public string text; }
class Tile { public bool active=true; public void Active(bool v) {active=v;} public void SetMode(bool v) {} }
class FactionController {
    public Label[] info_text={new Label(),new Label(),new Label()};
    public Tile[] actions_buttons_column_0={},actions_buttons_column_1={},actions_buttons_column_2={};
}
class GameState { public int[] somethings=new int[212]; public int party=2; }
class GlobalScript { public static GlobalScript inst=new GlobalScript();public GameState gameState=new GameState(); }
class MessageManager {
    public static string initial,rendered;
    public static string Perenos(Font f,float width,string text,int size,ref int lines,ref float measured) {
        string result=text==initial?rendered:text;
        var rows=result.Split('\n');lines=rows.Length;measured=0;
        foreach(string row in rows)measured=Math.Max(measured,row.Length);
        return result;
    }
}
class SaveNameLayout {
    public static PanelSource panelTipSource = new PanelSource();
    public static bool translated=true;
    public static bool ChineseVoting() {return translated;}
'''

CASES = r'''
    static void Check(bool ok) {if(!ok)throw new Exception("Unexpected panel feedback");}
    static void Wrap(string original,string layout,string expected) {
        MessageManager.initial=original;MessageManager.rendered=layout;
        int lines=0;float measured=0;
        string got=WrapPanelNumbers(new Font(),6,original,12,ref lines,ref measured);
        if(got!=expected)throw new Exception("Unexpected wrap: "+got);
        Check(lines==expected.Split('\n').Length&&measured>0);
    }
    static void Research(FactionController panel,int selected,int progress,string title) {
        var state=GlobalScript.inst.gameState;
        state.somethings[211]=selected;if(selected!=0)state.somethings[selected]=progress;
        panel.info_text[0].text="研究中：";panel.info_text[1].text="通信";panel.info_text[2].text=progress+"/20";
        ApplyResearchAvailability(panel);Check(panel.info_text[0].text==title);
        if(selected==0&&translated)Check(panel.info_text[1].text=="尚未选定"&&panel.info_text[2].text=="—");
        else Check(panel.info_text[1].text=="通信"&&panel.info_text[2].text==progress+"/20");
    }
    static void Main() {
        const string debit="<color=red>支出：-120.0</color>";
        const string broken="<color=red>支出：-\n120.0</color>";
        Wrap(debit,broken,"<color=red>支出：\n-120.0</color>");
        Wrap("于1992年3月27日成立","于1992年3月2\n7日成立","于1992年3月\n27日成立");
        Wrap("总计 +2.5%","总计 +2\n.5%","总计\n+2.5%");
        Wrap("已有分行\n9月","已有分行\n9月","已有分行\n9月");
        Wrap("12345678900","12345\n678900","12345\n678900");
        Wrap("数值 120%","数值\n120%","数值\n120%");
        const string treaty="在阿拉木图签署";
        const string splitCity="在阿拉\n木图签署";
        panelTipSource.gameObject.scene.buildIndex=9;
        Wrap(treaty,splitCity,"在\n阿拉木图签署");
        panelTipSource.gameObject.scene.buildIndex=8;
        Wrap(treaty,splitCity,splitCity);
        var panel=new FactionController();Research(panel,0,0,"当前课题：");
        Research(panel,166,19,"研究中：");Research(panel,166,20,"已完成：");
        Research(panel,180,21,"已完成：");Research(panel,167,1,"研究中：");
        translated=false;Wrap(debit,broken,broken);Research(panel,166,20,"研究中：");
        translated=true;panelTipSource=null;Wrap(debit,broken,broken);
    }
}
'''
