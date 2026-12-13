"""Build the localization and player-gain hooks from the verified Steam assembly."""
import hashlib
import os
from pathlib import Path
import subprocess
import tempfile
import zipfile

HERE = Path(__file__).resolve().parent
FILE = 'Managed/Assembly-CSharp.dll'
ORIGINAL = 'b421226acdfd29f27f64758378b0ab94af76f89566d9ad1e9280df913c8646ef'
LOCALIZED = '5401f594fb412dd69b74dde8d02281e5411666b6d7a1f4d7bd86e99bcd7e71fc'
PATCHED = 'af95e1b6f1dfe968a5087edb295363a3f62c97acaa77dc36098aba935235c32f'
LEGACY_GAIN_ASSEMBLIES = {
    'a287f5cd1d474de1600a1597db6a670c9b4e6b2e2584164aa261ceec4107d70a',  # v1.3.25.1
    'd91fc2598b52fc9e8a0c9c66591527186d90af0f481f37a3de3d6afe3ae1a87d',  # v1.3.25 before the desktop UI refresh
    'c1e7b0de48944e183cf2e11913be0fcde6d289c38adf3f9e9797a37db89459d2',  # v1.3.24
    'b73360de265da7aab3764fdf7cb49ec9a8364e0bfbf0cac347a0e62665d5be6a',  # v1.3.22–1.3.23
    '81b33475661760b16b836668c19dcfc1be9d156d66bef84c6eb8c234cf098f26',  # v1.3.21
    '0f6112a758ae381cd91c1c2ca9734ee38f2fab3e29bcd05ddfc22cb937edfee2',  # v1.3.20
    '7e9270db3730b3027eeabb63e4281a35e1a028e881a1318112e1e1d02b8d5ff5',  # v1.3.18
    '828019ecf1936ed982d0a7ed4988897a3bb45fccf86b2824927de089023cc701',  # v1.3.17
    'f5bb4e6ad9641a0fd4b9d2e681e867dfa86f7a89be6f984e88cbfeb117563bd0',  # v1.3.16
    'b9bd4c53232dbc6e6a7da8f503d64bad86f9123629c2f1d48cda440617a18f97',  # v1.3.15
    '1b55ee56e56f2e6949ae2c301b07c364911e2a74278931171ed08e78cf2bb83b',  # v1.3.14
    '08f9a6d6509d7b80e7d45cd7476f773a0de42cfdb87df4d6b59e607c81225b29',  # v1.3.13
    'a1d9686e5aa96fb66b45b419814c0d441ad2f74781de743a36aad12f0e743518',  # v1.3.12
    '809dab5f41481b41ce9b9c79cb6009a98f83218156ad5fd5d74d7550ffe8fb46',  # v1.3.11
    '2e20ba88974b30de52fe2afa333c71f96a604a330a81c9d66922920c28789eb4',  # v1.3.10
    '2659834d92be1d65edd815bc5a6b6b59931bce41b3ce9b8f0498cee85583a51d',  # v1.3.9
    '5458035d7bed543447deb87d4b4f889c3d335e242a7d7ffde7f182fd9d7bc510',  # v1.3.8
    '734b8c3ffbf403f414725bc156fd2fca290a24bd2ca354f5830af1f38ecb516a',
    '1a008d155f3d540a82fdd625702bbaf577a90e2d8d27bcdd31018f0d9d4a3064',
}
CECIL = 'd2a23832aaa948ba9a01acc42b5726e34c5f995958f1b30d45c0e7c70b3a72d5'


def build(original, managed):
    if hashlib.sha256(original).hexdigest() != ORIGINAL:
        raise ValueError('游戏界面程序与已适配的 Steam 构建不符。')
    framework = Path(os.environ['SystemRoot']) / 'Microsoft.NET'
    compiler = next((p for p in (framework / 'Framework64/v4.0.30319/csc.exe',
                                 framework / 'Framework/v4.0.30319/csc.exe') if p.is_file()), None)
    if compiler is None:
        raise ValueError('此 Windows 系统缺少 .NET Framework 4 编译组件，无法构建游戏界面组件。')
    package = HERE/'vendor/mono.cecil.0.11.6.nupkg'
    if hashlib.sha256(package.read_bytes()).hexdigest() != CECIL:
        raise ValueError('Mono.Cecil 组件的校验值不符。')
    with tempfile.TemporaryDirectory(prefix='collapse-save-names-') as directory:
        work = Path(directory)
        with zipfile.ZipFile(package) as bundled:
            (work/'Mono.Cecil.dll').write_bytes(bundled.read('lib/net40/Mono.Cecil.dll'))
        source = work/'Assembly-CSharp.dll'
        source.write_bytes(original)
        helper = work/'OurSaveNameLayout.dll'
        builder = work/'BuildSaveNameLayout.exe'
        target = work/'localized.dll'
        references = [managed/name for name in ('mscorlib.dll', 'netstandard.dll', 'System.dll',
                                                 'UnityEngine.CoreModule.dll', 'UnityEngine.TextRenderingModule.dll',
                                                 'UnityEngine.Physics2DModule.dll')]
        def run(command):
            try:
                result = subprocess.run(command, cwd=work, capture_output=True,
                                        creationflags=subprocess.CREATE_NO_WINDOW, timeout=90)
            except subprocess.TimeoutExpired as exc:
                raise ValueError('本地生成游戏界面组件超时，请重试安装。') from exc
            if result.returncode:
                detail = (result.stderr or result.stdout).decode(errors='replace').strip()
                raise ValueError('本地生成游戏界面组件失败。\n' + detail[-1200:])
        run([compiler, '/nologo', '/codepage:65001', '/noconfig', '/nostdlib+', '/target:library', '/optimize+',
             '/out:'+str(helper), *('/r:'+str(p) for p in [*references,source]), HERE/'SaveNameLayout.cs',
             HERE/'DiplomacyLayout.cs', HERE/'VotingPanel.cs', HERE/'VotingLayout.cs', HERE/'CurrencyTooltip.cs', HERE/'EndingLayout.cs',
             HERE/'FactionPanelLayout.cs', HERE/'AdjacentHeader.cs', HERE/'CabinetLayout.cs', HERE/'StatisticsLayout.cs',
             HERE/'CabinetHitTargets.cs', HERE/'TransactionalSaves.cs', HERE/'EventChoiceLayout.cs',
             HERE/'ResearchActionFeedback.cs', HERE/'MinistryShortcutLayout.cs', HERE/'MinistryWizardLayout.cs',
             HERE/'NewspaperTooltip.cs', HERE/'PanelTextLayout.cs', HERE/'PanelActionFeedback.cs', HERE/'MapPanelTooltip.cs',
             HERE/'FamilyTuition.cs', HERE/'EventModifierPreview.cs', HERE/'EventModifierIndex.cs', HERE/'NeighbourNames.cs',
             HERE/'RegionActionFeedback.cs', HERE/'RegionSettlementPreview.cs', HERE/'RegionProjectActions.cs',
             HERE/'RegionMembershipBadge.cs', HERE/'RegionMapReadability.cs'])
        run([compiler, '/nologo', '/codepage:65001', '/optimize+', '/r:'+str(work/'Mono.Cecil.dll'),
             '/out:'+str(builder), HERE/'BuildSaveNameLayout.cs', HERE/'BuildVotingPanel.cs',
             HERE/'BuildMysticalIntro.cs', HERE/'BuildCurrencyTooltip.cs', HERE/'BuildCampaignVacancies.cs', HERE/'BuildKoreaEvent.cs',
             HERE/'BuildIraqEvent.cs', HERE/'BuildAdjacentHeader.cs', HERE/'BuildCabinetLayout.cs', HERE/'BuildScienceProgress.cs',
             HERE/'BuildStatisticsLayout.cs', HERE/'BuildRallyEvent.cs', HERE/'BuildCabinetHitTargets.cs',
             HERE/'BuildTransactionalSaves.cs', HERE/'BuildEventChoiceLayout.cs', HERE/'BuildFactionActions.cs',
             HERE/'BuildMinistryShortcuts.cs', HERE/'BuildMinistryWizardLayout.cs', HERE/'BuildNewspaperTooltip.cs',
             HERE/'BuildPanelTextLayout.cs', HERE/'BuildPanelActionFeedback.cs', HERE/'BuildMapPanelTooltip.cs',
             HERE/'BuildFamilyEventReceipts.cs', HERE/'BuildEventModifierPreview.cs', HERE/'BuildNeighbourNames.cs',
             HERE/'BuildRegionActionFeedback.cs', HERE/'BuildRegionProjectActions.cs', HERE/'BuildRegionMapReadability.cs'])
        run([builder,source,helper,target,managed,HERE/'display_literals.tsv'])
        out = target.read_bytes()
        localized_hash = hashlib.sha256(out).hexdigest()
        if localized_hash != LOCALIZED:
            raise ValueError(f'本地生成的游戏界面组件与汉化发行基准不一致：{localized_hash}')

        localized = work/'localized'/'Assembly-CSharp.dll'
        localized.parent.mkdir()
        localized.write_bytes(out)
        gain_helper = work/'PlayerGainTemplate.dll'
        gain_builder = work/'BuildPlayerGains.exe'
        final = work/'with-player-gains.dll'
        gain_references = [*references, *(managed/name for name in (
            'UnityEngine.IMGUIModule.dll', 'UnityEngine.UI.dll', 'UnityEngine.UIModule.dll',
            'UnityEngine.InputLegacyModule.dll')),
            localized]
        run([compiler, '/nologo', '/codepage:65001', '/noconfig', '/nostdlib+', '/target:library', '/optimize+',
             '/out:'+str(gain_helper), *('/r:'+str(p) for p in gain_references),
             HERE/'MediaBanTarget.cs', HERE/'PlayerGainSettings.cs', HERE/'PlayerGainSettlement.cs', HERE/'PlayerGainMenu.cs',
             HERE/'MinistryFunding.cs', HERE/'LegislativeBribery.cs', HERE/'LegislativeBribeMenu.cs',
             HERE/'CabinetBribery.cs', HERE/'OppositionBribery.cs', HERE/'PartyLegislationSettings.cs',
             HERE/'CabinetPortfolioBribery.cs', HERE/'CabinetPortfolioBribeMenu.cs'])
        run([compiler, '/nologo', '/codepage:65001', '/optimize+', '/r:'+str(work/'Mono.Cecil.dll'),
             '/out:'+str(gain_builder), HERE/'BuildPlayerGains.cs', HERE/'BuildMinistryFunding.cs',
             HERE/'BuildLegislativeBribery.cs', HERE/'BuildCabinetBribery.cs', HERE/'BuildMediaBan.cs'])
        run([gain_builder, localized, gain_helper, final, work/'player-gain-sites.tsv', managed])
        patched = final.read_bytes()
        actual = hashlib.sha256(patched).hexdigest()
        if actual != PATCHED:
            raise ValueError(f'本地生成的收益加成组件与发行基准不一致：{actual}')
        return patched
