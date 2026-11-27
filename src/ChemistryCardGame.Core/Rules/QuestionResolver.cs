using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Rules;

public sealed record ChallengeAnswerResolution(bool WasCorrect, int RewardLp, int CorrectShuffledIndex, string Explanation);

public sealed class QuestionResolver
{
    public ActiveChallengeState OpenChallenge(
        PlayerMatchState owner,
        ChallengeCard cardDef,
        Guid cardInstanceId,
        QuestionDataDto question,
        IRandomProvider random,
        RuleConfig rules,
        DateTimeOffset nowUtc)
    {
        owner.RecordChallengeUsed(rules);

        var indices = Enumerable.Range(0, question.Options.Count).ToList();
        for (int i = indices.Count - 1; i > 0; i--)
        {
            int j = random.NextInt(0, i + 1);
            (indices[i], indices[j]) = (indices[j], indices[i]);
        }

        int correctShuffledIdx = indices.IndexOf(question.CorrectOptionIndex);
        if (correctShuffledIdx < 0)
            throw new InvalidCardDataException($"Câu hỏi '{question.QuestionId}' có đáp án đúng ngoài phạm vi.");

        var expiresAt = nowUtc.AddSeconds(rules.ChallengeTimeLimitSeconds);
        return new ActiveChallengeState(
            cardInstanceId,
            owner.PlayerId,
            question,
            indices.AsReadOnly(),
            correctShuffledIdx,
            expiresAt);
    }

    public ChallengeAnswerResolution SubmitAnswer(
        MatchSession session,
        PlayerMatchState owner,
        int chosenShuffledIndex,
        RuleConfig rules,
        DateTimeOffset nowUtc)
    {
        var active = session.ActiveChallenge
            ?? throw new MatchRuleViolationException("Hiện không có câu hỏi Thử Thách nào đang mở.");

        if (active.OwnerPlayerId != owner.PlayerId)
            throw new MatchRuleViolationException("Bạn không phải người kích hoạt câu hỏi Thử Thách này.");

        bool correct = active.LockAnswer(chosenShuffledIndex, nowUtc);
        int reward = 0;
        if (correct)
        {
            var (oldLp, newLp) = owner.LifePoints.Heal(rules.ChallengeCorrectRewardLp);
            reward = newLp - oldLp;
        }

        return new ChallengeAnswerResolution(
            correct,
            reward,
            active.CorrectShuffledIndex,
            active.Question.Explanation);
    }
}
