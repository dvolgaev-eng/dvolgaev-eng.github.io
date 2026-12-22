using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Salesforce.GSAR.Core
{
    public enum IntentResolutionStatus
    {
        NoMatch,
        Matched,
        ConfirmationRequired,
        Ambiguous
    }

    [Serializable]
    public sealed class IntentCandidate
    {
        public string ActionId = string.Empty;
        public string ActionTitle = string.Empty;
        public double Confidence;
        public bool RequiresConfirmation;
        public string MatchedPhrase = string.Empty;
    }

    [Serializable]
    public sealed class IntentResolution
    {
        public IntentResolutionStatus Status;
        public string OriginalText = string.Empty;
        public string NormalizedText = string.Empty;
        public IntentCandidate Best;
        public List<IntentCandidate> Alternatives = new List<IntentCandidate>();
        public string ClarificationPrompt = string.Empty;

        public bool CanExecuteImmediately =>
            Status == IntentResolutionStatus.Matched &&
            Best != null &&
            !Best.RequiresConfirmation;
    }

    /// <summary>
    /// Deterministic, fully local intent matcher for the offline safety fallback.
    ///
    /// It does not replace an approved language model or professional procedure.
    /// It proposes a typed action from scenario-authored titles and intent hints.
    /// The caller remains responsible for clarification and confirmation before
    /// forwarding the action to the authoritative simulation engine.
    /// </summary>
    public sealed class IntentMatcher
    {
        private readonly double _minimumConfidence;
        private readonly double _ambiguityMargin;
        private readonly int _maximumAlternatives;

        public IntentMatcher(
            double minimumConfidence = 0.52,
            double ambiguityMargin = 0.08,
            int maximumAlternatives = 3)
        {
            if (minimumConfidence < 0 || minimumConfidence > 1)
                throw new ArgumentOutOfRangeException(nameof(minimumConfidence));
            if (ambiguityMargin < 0 || ambiguityMargin > 1)
                throw new ArgumentOutOfRangeException(nameof(ambiguityMargin));
            if (maximumAlternatives < 1)
                throw new ArgumentOutOfRangeException(nameof(maximumAlternatives));

            _minimumConfidence = minimumConfidence;
            _ambiguityMargin = ambiguityMargin;
            _maximumAlternatives = maximumAlternatives;
        }

        public IntentResolution Resolve(string text, IReadOnlyList<ActionDefinition> actions)
        {
            var original = text ?? string.Empty;
            var normalized = Normalize(original);
            var result = new IntentResolution
            {
                OriginalText = original,
                NormalizedText = normalized
            };

            if (string.IsNullOrWhiteSpace(normalized) || actions == null || actions.Count == 0)
            {
                result.Status = IntentResolutionStatus.NoMatch;
                result.ClarificationPrompt = BuildNoMatchPrompt(original);
                return result;
            }

            var candidates = actions
                .Where(action => action != null && !string.IsNullOrWhiteSpace(action.Id))
                .Select(action => ScoreAction(normalized, action))
                .Where(candidate => candidate.Confidence > 0)
                .OrderByDescending(candidate => candidate.Confidence)
                .ThenBy(candidate => candidate.ActionId, StringComparer.Ordinal)
                .ToList();

            if (candidates.Count == 0 || candidates[0].Confidence < _minimumConfidence)
            {
                result.Status = IntentResolutionStatus.NoMatch;
                result.Alternatives = candidates.Take(_maximumAlternatives).ToList();
                result.ClarificationPrompt = BuildNoMatchPrompt(original);
                return result;
            }

            result.Best = candidates[0];
            result.Alternatives = candidates.Skip(1).Take(_maximumAlternatives).ToList();

            if (candidates.Count > 1 &&
                candidates[1].Confidence >= _minimumConfidence &&
                candidates[0].Confidence - candidates[1].Confidence <= _ambiguityMargin)
            {
                result.Status = IntentResolutionStatus.Ambiguous;
                result.ClarificationPrompt = BuildAmbiguityPrompt(candidates[0], candidates[1]);
                return result;
            }

            if (result.Best.RequiresConfirmation)
            {
                result.Status = IntentResolutionStatus.ConfirmationRequired;
                result.ClarificationPrompt = BuildConfirmationPrompt(result.Best);
                return result;
            }

            result.Status = IntentResolutionStatus.Matched;
            return result;
        }

        private static IntentCandidate ScoreAction(string normalizedInput, ActionDefinition action)
        {
            var phrases = new List<string>();
            if (!string.IsNullOrWhiteSpace(action.Title))
                phrases.Add(action.Title);
            if (action.IntentHints != null)
                phrases.AddRange(action.IntentHints.Where(hint => !string.IsNullOrWhiteSpace(hint)));

            var bestScore = 0.0;
            var bestPhrase = string.Empty;

            foreach (var phrase in phrases)
            {
                var normalizedPhrase = Normalize(phrase);
                if (string.IsNullOrWhiteSpace(normalizedPhrase))
                    continue;

                var score = ScorePhrase(normalizedInput, normalizedPhrase);
                if (score <= bestScore)
                    continue;

                bestScore = score;
                bestPhrase = phrase;
            }

            return new IntentCandidate
            {
                ActionId = action.Id,
                ActionTitle = action.Title,
                Confidence = Math.Max(0, Math.Min(1, bestScore)),
                RequiresConfirmation = action.RequiresConfirmation,
                MatchedPhrase = bestPhrase
            };
        }

        private static double ScorePhrase(string input, string phrase)
        {
            if (string.Equals(input, phrase, StringComparison.Ordinal))
                return 1.0;

            if (ContainsWholePhrase(input, phrase))
                return 0.96;

            if (ContainsWholePhrase(phrase, input) && input.Length >= 4)
                return 0.84;

            var inputTokens = Tokenize(input);
            var phraseTokens = Tokenize(phrase);
            if (inputTokens.Count == 0 || phraseTokens.Count == 0)
                return 0;

            var intersection = inputTokens.Intersect(phraseTokens, StringComparer.Ordinal).Count();
            if (intersection == 0)
                return 0;

            var union = inputTokens.Union(phraseTokens, StringComparer.Ordinal).Count();
            var phraseCoverage = intersection / (double)phraseTokens.Count;
            var inputCoverage = intersection / (double)inputTokens.Count;
            var jaccard = union == 0 ? 0 : intersection / (double)union;

            var weighted = phraseCoverage * 0.52 + inputCoverage * 0.28 + jaccard * 0.20;
            if (phraseCoverage >= 0.8)
                weighted += 0.08;

            return Math.Min(0.93, weighted);
        }

        private static bool ContainsWholePhrase(string text, string phrase)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(phrase))
                return false;

            var paddedText = " " + text + " ";
            var paddedPhrase = " " + phrase + " ";
            return paddedText.IndexOf(paddedPhrase, StringComparison.Ordinal) >= 0;
        }

        public static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            var previousWasSpace = true;

            foreach (var character in decomposed)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(character);
                if (category == UnicodeCategory.NonSpacingMark)
                    continue;

                if (char.IsLetterOrDigit(character))
                {
                    builder.Append(character);
                    previousWasSpace = false;
                }
                else if (!previousWasSpace)
                {
                    builder.Append(' ');
                    previousWasSpace = true;
                }
            }

            return builder.ToString().Trim().Normalize(NormalizationForm.FormC);
        }

        private static HashSet<string> Tokenize(string value)
        {
            return new HashSet<string>(
                value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries),
                StringComparer.Ordinal);
        }

        private static string BuildConfirmationPrompt(IntentCandidate candidate)
        {
            return "Confirm execution of: " + candidate.ActionTitle + "?";
        }

        private static string BuildAmbiguityPrompt(IntentCandidate first, IntentCandidate second)
        {
            return "Did you mean ‘" + first.ActionTitle + "’ or ‘" + second.ActionTitle + "’?";
        }

        private static string BuildNoMatchPrompt(string original)
        {
            return string.IsNullOrWhiteSpace(original)
                ? "Please describe the action you want to take."
                : "I am not confident I understood that action. Please clarify briefly.";
        }
    }
}
