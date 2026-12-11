using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class PresidentHanko : Hanko
{
    public override string SourceEnemyId => "enemy_2139_shdbj2";
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("ENEMIES.PRESIDENT_HANKO.name");
    public override int MinInitialHp => 200;
}
