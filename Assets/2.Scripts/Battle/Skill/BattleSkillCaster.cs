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
        if (caster == null || !field.TryGetPosition(caster, out GridPosition position))
        {
            return false;
        }

        return CanCastFrom(caster, position);
    }

    public bool CanTarget(BattleUnit caster, BattleField field, GridPosition center)
    {
        if (caster == null || !field.TryGetPosition(caster, out GridPosition position))
        {
            return false;
        }

        return CanTargetFrom(caster, field, position, center);
    }

    // from 칸에 있다고 가정 (적 AI용)
    public bool CanTargetFrom(BattleUnit caster, BattleField field, GridPosition from, GridPosition center)
    {
        if (caster == null || !CanCastFrom(caster, from))
        {
            return false;
        }

        BattleSkill skill = caster.Data.Skill;
        if (skill.TargetSide == SkillTargetSide.Own && center != from)
        {
            return false; // 우리 편 스킬의 가운데는 자기 칸뿐
        }

        return skill.CanTarget(GetTargetGrid(skill, caster, field), center);
    }

    private bool CanCastFrom(BattleUnit caster, GridPosition from)
    {
        BattleSkill skill = caster.Data.Skill;
        if (skill == null)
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

        // 우리 편 스킬은 공격이 아니라서 공격 자리 규칙을 보지 않는다.
        return skill.TargetSide == SkillTargetSide.Own || traits.CanAttackFrom(from.Line);
    }

    // 상대 편 스킬이면 맞힐 적 수, 우리 편 스킬이면 받을 동료 수
    public int CountTargets(BattleUnit caster, BattleField field, GridPosition center)
    {
        if (caster == null || caster.Data.Skill == null)
        {
            return 0;
        }

        BattleSkill skill = caster.Data.Skill;
        return skill.CountTargets(GetTargetGrid(skill, caster, field), center);
    }

    // 결과는 results를 비우고 채운다. 스킬 쪽은 더하기만 하면 된다.
    public void Cast(BattleUnit caster, BattleField field, GridPosition center, List<AttackResult> results)
    {
        results.Clear();
        BattleSkill skill = caster.Data.Skill;
        skill.Cast(caster, GetTargetGrid(skill, caster, field), center, damageSettings, results);
        caster.StartSkillCooldown(skill.Cooldown);
    }

    private static BattleGrid GetTargetGrid(BattleSkill skill, BattleUnit caster, BattleField field)
    {
        return skill.TargetSide == SkillTargetSide.Own ? field.GetGrid(caster.Team) : field.GetOpponentGrid(caster.Team);
    }
}
