using System.Collections.Generic;

public class BattleSkillCaster
{
    private readonly DamageSettings damageSettings;
    private readonly UnitTraitTable traitTable;

    public BattleSkillCaster(DamageSettings damageSettings, UnitTraitTable traitTable)
    {
        this.damageSettings = damageSettings;
        this.traitTable = traitTable;
    }

    public bool CanCast(BattleUnit caster, BattleField field)
    {
        if (caster == null || caster.Data.Skill == null)
        {
            return false; // 스킬이 없음
        }

        if (!caster.IsSkillReady)
        {
            return false; // 쿨타임 중
        }

        if (!traitTable.TryGetTraits(caster.Data.UnitTypeId, out UnitTraits traits))
        {
            return false;
        }

        // 공격과 같은 자리 규칙: 전열이거나, 후열에서도 공격할 수 있는 직업
        if (!field.TryGetPosition(caster, out GridPosition position))
        {
            return false;
        }

        return position.Line == GridLine.Front || traits.CanAttackFromBack;
    }

    public bool CanTarget(BattleUnit caster, BattleField field, GridPosition center)
    {
        return CanCast(caster, field) && caster.Data.Skill.CanTarget(field.GetOpponentGrid(caster.Team), center);
    }

    public int CountTargets(BattleUnit caster, BattleField field, GridPosition center)
    {
        if (caster == null || caster.Data.Skill == null)
        {
            return 0;
        }

        return caster.Data.Skill.CountTargets(field.GetOpponentGrid(caster.Team), center);
    }

    // 결과는 results를 비우고 채운다. 스킬 쪽은 더하기만 하면 된다.
    public void Cast(BattleUnit caster, BattleField field, GridPosition center, List<AttackResult> results)
    {
        results.Clear();
        BattleSkill skill = caster.Data.Skill;
        skill.Cast(caster, field.GetOpponentGrid(caster.Team), center, damageSettings, results);
        caster.StartSkillCooldown(skill.Cooldown);
    }
}
