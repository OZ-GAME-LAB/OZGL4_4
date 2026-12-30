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

    public bool CanCast(BattleUnit caster, int skillIndex, BattleField field)
    {
        if (caster == null || !field.TryGetPosition(caster, out GridPosition position))
        {
            return false;
        }

        return CanCastFrom(caster, skillIndex, position);
    }

    public bool CanTarget(BattleUnit caster, int skillIndex, BattleField field, GridPosition center)
    {
        if (caster == null || !field.TryGetPosition(caster, out GridPosition position))
        {
            return false;
        }

        return CanTargetFrom(caster, skillIndex, field, position, center);
    }

    // from 칸에 있다고 가정 (적 AI용)
    public bool CanTargetFrom(BattleUnit caster, int skillIndex, BattleField field, GridPosition from, GridPosition center)
    {
        if (caster == null || !CanCastFrom(caster, skillIndex, from))
        {
            return false;
        }

        BattleSkill skill = caster.Data.GetSkill(skillIndex);
        if (skill.TargetSide == SkillTargetSide.Own && center != from)
        {
            return false; // 우리 편 스킬의 가운데는 자기 칸뿐
        }

        if (skill.TargetSide == SkillTargetSide.OwnCell && center == from)
        {
            return false; // 옮겨 갈 칸은 아직 비어 보여도 시전자가 설 자리다
        }

        return skill.CanAimFrom(from, center) && skill.CanTarget(GetTargetGrid(skill, caster, field), center);
    }

    private bool CanCastFrom(BattleUnit caster, int skillIndex, GridPosition from)
    {
        if (!HasSkill(caster, skillIndex))
        {
            return false;
        }

        if (caster.GetSkillCooldown(skillIndex) > 0)
        {
            return false; // 쿨타임 중
        }

        if (!traitTable.TryGetTraits(caster.Data.UnitTypeId, out UnitTraits traits))
        {
            return false;
        }

        // 우리 편 스킬은 공격이 아니라서 공격 자리 규칙을 보지 않는다.
        return caster.Data.GetSkill(skillIndex).TargetSide != SkillTargetSide.Opponent || traits.CanAttackFrom(from.Line);
    }

    // 상대 편 스킬이면 맞힐 적 수, 우리 편 스킬이면 받을 동료 수
    public int CountTargets(BattleUnit caster, int skillIndex, BattleField field, GridPosition center)
    {
        if (caster == null || !HasSkill(caster, skillIndex))
        {
            return 0;
        }

        BattleSkill skill = caster.Data.GetSkill(skillIndex);
        return skill.CountTargets(GetTargetGrid(skill, caster, field), center);
    }

    // 상대 편 스킬이 겨눈 칸의 유닛. 우리 편 스킬이거나 빈 칸이면 null
    public BattleUnit GetTarget(BattleUnit caster, int skillIndex, BattleField field, GridPosition center)
    {
        if (caster == null || !HasSkill(caster, skillIndex) || !BattleGrid.IsInside(center))
        {
            return null;
        }

        BattleSkill skill = caster.Data.GetSkill(skillIndex);
        return skill.TargetSide == SkillTargetSide.Opponent ? GetTargetGrid(skill, caster, field).GetUnit(center) : null;
    }

    public int GetDamage(BattleUnit caster, int skillIndex, BattleUnit target)
    {
        if (caster == null || target == null || !HasSkill(caster, skillIndex))
        {
            return 0;
        }

        return caster.Data.GetSkill(skillIndex).GetDamage(caster, target, damageSettings);
    }

    // 결과는 results를 비우고 채운다. 스킬 쪽은 더하기만 하면 된다.
    public void Cast(BattleUnit caster, int skillIndex, BattleField field, GridPosition center, List<AttackResult> results)
    {
        results.Clear();
        BattleSkill skill = caster.Data.GetSkill(skillIndex);
        skill.Cast(caster, GetTargetGrid(skill, caster, field), center, damageSettings, results);
        caster.StartSkillCooldown(skillIndex, skill.Cooldown);
    }

    private static bool HasSkill(BattleUnit caster, int skillIndex)
    {
        return skillIndex >= 0 && skillIndex < caster.Data.SkillCount;
    }

    private static BattleGrid GetTargetGrid(BattleSkill skill, BattleUnit caster, BattleField field)
    {
        return skill.TargetSide == SkillTargetSide.Opponent ? field.GetOpponentGrid(caster.Team) : field.GetGrid(caster.Team);
    }
}
