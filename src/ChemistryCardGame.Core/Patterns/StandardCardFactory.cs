using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Patterns;

/// <summary>
/// Factory Method pattern: constructs concrete CardDefinition subclasses from JSON catalog DTOs.
/// </summary>
public interface ICardFactory
{
    CardDefinition Create(CardDataDto dto);
}

public sealed class StandardCardFactory : ICardFactory
{
    public CardDefinition Create(CardDataDto dto)
    {
        if (!Enum.TryParse<CardCategory>(dto.Category, ignoreCase: true, out var category))
            throw new InvalidCardDataException($"Nhóm thẻ không hợp lệ: '{dto.Category}' ({dto.Id}).");

        return category switch
        {
            CardCategory.Element => new ElementCard(dto),
            CardCategory.Compound => new CompoundCard(dto),
            CardCategory.Spell => new SpellCard(dto),
            CardCategory.Trap => new TrapCard(dto),
            CardCategory.Balance => new BalanceCard(dto),
            CardCategory.Challenge => new ChallengeCard(dto),
            _ => throw new InvalidCardDataException($"Không hỗ trợ loại thẻ: {category}")
        };
    }
}
