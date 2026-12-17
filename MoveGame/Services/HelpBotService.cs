using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MoveGame.Models;

namespace MoveGame.Services;

// The bot operates on OpenAI API. It is (somewhat) immune to hacking.
public class HelpBotService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly GameRules _rules;
    private readonly ILogger<HelpBotService> _logger;

    private static readonly string[] BeatWords = new string[] { "beat", "defeat", "win", "crush", "overcome" };
    private static readonly string[] LoseWords = new string[] { "lose", "loses", "lost", "losing" };
    private static readonly string[] PassiveWords = new string[] { "beaten by", "defeated by", "beat by" };

    public HelpBotService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        GameRules rules,
        ILogger<HelpBotService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _rules = rules;
        _logger = logger;
    }

    public async Task<AskResponse> AskAsync(string question, List<string> moves)
    {
        string apiKey = _configuration["LLM_API_KEY"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                string answer = await AskModelAsync(apiKey, question, moves);
                if (!string.IsNullOrWhiteSpace(answer))
                {
                    AskResponse modelResponse = new AskResponse();
                    modelResponse.Answer = answer.Trim();
                    modelResponse.Source = "ai";
                    return modelResponse;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Help bot model call failed, using built-in answers.");
            }
        }

        AskResponse response = new AskResponse();
        response.Answer = AnswerWithRules(question, moves);
        response.Source = "rules";
        return response;
    }

    private async Task<string> AskModelAsync(string apiKey, string question, List<string> moves)
    {
        string baseUrl = _configuration["LLM_BASE_URL"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = "https://api.openai.com/v1";
        }
        string model = _configuration["LLM_MODEL"];
        if (string.IsNullOrWhiteSpace(model))
        {
            model = "gpt-4o-mini";
        }

        ChatMessage systemMessage = new ChatMessage();
        systemMessage.Role = "system";
        systemMessage.Content = BuildSystemPrompt(moves);

        ChatMessage userMessage = new ChatMessage();
        userMessage.Role = "user";
        userMessage.Content = question;

        ChatRequest body = new ChatRequest();
        body.Model = model;
        body.Messages.Add(systemMessage);
        body.Messages.Add(userMessage);

        HttpClient client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);

        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, baseUrl.TrimEnd('/') + "/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        HttpResponseMessage response = await client.SendAsync(request);
        string responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Help bot model returned status {Status}.", (int)response.StatusCode);
            return "";
        }

        using JsonDocument document = JsonDocument.Parse(responseText);
        JsonElement choices = document.RootElement.GetProperty("choices");
        JsonElement message = choices[0].GetProperty("message");
        return message.GetProperty("content").GetString();
    }

    private string BuildSystemPrompt(List<string> moves)
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine("You are the help bot of a Rock-Paper-Scissors style game with a custom set of moves.");
        text.AppendLine("Answer in English, in at most 4 short sentences, using only the facts below.");
        text.AppendLine("If the question is not about this game, politely say you can only help with the game.");
        text.AppendLine();
        text.AppendLine(BuildFacts(moves));
        text.AppendLine();
        text.AppendLine("Strategy: the computer picks uniformly at random and commits to its move before the player chooses,");
        text.AppendLine("so no strategy beats random play. For every move the chances are the same: win k/n, lose k/n, draw 1/n.");
        text.AppendLine("Fairness: before the player chooses, the computer shows HMAC-SHA256(key, its move). After the round it");
        text.AppendLine("reveals the key and the move, so the player can recompute the HMAC and check that the move was not changed.");
        return text.ToString();
    }

    private string BuildFacts(List<string> moves)
    {
        int count = moves.Count;
        int half = (count - 1) / 2;

        StringBuilder text = new StringBuilder();
        text.AppendLine("Number of moves n = " + count + ", k = " + half + ".");
        text.AppendLine("Moves in order: " + string.Join(", ", moves) + ".");
        text.AppendLine("Rule: each move beats the " + half + " moves before it in the list (wrapping around) and loses to the " + half + " moves after it.");
        for (int i = 0; i < count; i++)
        {
            text.AppendLine(DescribeMove(i, moves));
        }
        return text.ToString();
    }

    private class Mention
    {
        public int MoveIndex { get; set; }
        public int Position { get; set; }
    }

    private string AnswerWithRules(string question, List<string> moves)
    {
        string text = question.ToLowerInvariant();
        int count = moves.Count;

        List<Mention> mentions = FindMentions(text, moves);

        int beatPos = FindStem(text, BeatWords);
        int losePos = FindStem(text, LoseWords);
        int passivePos = FindStem(text, PassiveWords);

        bool hasVerb = beatPos >= 0 || losePos >= 0 || passivePos >= 0;
        bool askLose = passivePos >= 0 || (losePos >= 0 && (beatPos < 0 || losePos < beatPos));
        int verbPos = beatPos;
        if (passivePos >= 0)
        {
            verbPos = passivePos;
        }
        else if (askLose)
        {
            verbPos = losePos;
        }

        if (mentions.Count >= 2)
        {
            return AnswerAboutTwoMoves(mentions[0].MoveIndex, mentions[1].MoveIndex, moves, hasVerb, askLose);
        }

        if (mentions.Count == 1)
        {
            return AnswerAboutOneMove(mentions[0], moves, text, hasVerb, askLose, passivePos >= 0, verbPos);
        }

        if (ContainsAny(text, new string[] { "strateg", "best", "tip", "advice", "optimal", "tactic", "trick" }))
        {
            return AnswerStrategy(count);
        }
        if (ContainsAny(text, new string[] { "hmac", "fair", "verify", "cheat", "commit", "proof", "prove" }))
        {
            return "Before you choose, the computer shows an HMAC-SHA256 code that seals its move. "
                 + "After the round it reveals the secret key and its move. Compute HMAC-SHA256 with that key over the move name "
                 + "(the page does it for you, and any online HMAC tool gives the same result). "
                 + "If the codes match, the computer could not have changed its move after your choice.";
        }
        if (ContainsAny(text, new string[] { "draw", "tie" }))
        {
            return "A round is a draw when you and the computer pick the same move.";
        }
        if (ContainsAny(text, new string[] { "rule", "work", "how do", "how does", "how to", "play" }))
        {
            int half = (count - 1) / 2;
            return "Pick one move per round. With " + count + " moves, every move beats the " + half
                 + " moves before it in the list (wrapping around) and loses to the " + half
                 + " moves after it. Open Moves to rename or reorder them, which changes the rules.";
        }
        if (ContainsAny(text, new string[] { "list", "which moves", "what moves", "available", "order", "all moves" }))
        {
            return "The moves, in order, are: " + string.Join(", ", moves) + ".";
        }

        return "I can help with the rules of your current move set. Try asking: \"What move wins against "
             + moves[0] + "?\", \"Does " + moves[1] + " beat " + moves[0] + "?\" or \"What is the best possible strategy?\"";
    }

    private string AnswerAboutTwoMoves(int first, int second, List<string> moves, bool hasVerb, bool askLose)
    {
        RoundOutcome firstAgainstSecond = _rules.GetOutcome(first, second, moves.Count);

        string fact;
        if (firstAgainstSecond == RoundOutcome.Win)
        {
            fact = moves[first] + " beats " + moves[second] + ".";
        }
        else
        {
            fact = moves[second] + " beats " + moves[first] + ".";
        }

        if (!hasVerb)
        {
            return fact;
        }

        bool yes;
        if (askLose)
        {
            yes = firstAgainstSecond == RoundOutcome.Lose;
        }
        else
        {
            yes = firstAgainstSecond == RoundOutcome.Win;
        }

        if (yes)
        {
            return "Yes. " + fact;
        }
        return "No. " + fact;
    }

    private string AnswerAboutOneMove(Mention mention, List<string> moves, string text, bool hasVerb, bool askLose, bool passive, int verbPos)
    {
        int index = mention.MoveIndex;
        string name = moves[index];

        bool askWhoBeatsIt;
        if (hasVerb)
        {
            if (passive)
            {
                askWhoBeatsIt = true;
            }
            else if (askLose)
            {
                askWhoBeatsIt = mention.Position < verbPos;
            }
            else
            {
                askWhoBeatsIt = verbPos < mention.Position;
            }
        }
        else if (ContainsAny(text, new string[] { "against", "counter", "versus", " vs" }))
        {
            askWhoBeatsIt = true;
        }
        else
        {
            return DescribeMove(index, moves);
        }

        if (askWhoBeatsIt)
        {
            List<int> winners = _rules.GetMovesBeating(index, moves.Count);
            return JoinMoves(winners, moves) + " beat" + (winners.Count == 1 ? "s " : " ") + name + ".";
        }

        List<int> beaten = _rules.GetBeatenMoves(index, moves.Count);
        return name + " beats " + JoinMoves(beaten, moves) + ".";
    }

    private string AnswerStrategy(int count)
    {
        int half = (count - 1) / 2;
        return "There is no winning strategy. The computer picks at random and commits to its move before you choose, "
             + "and every move beats " + half + " moves and loses to " + half + " moves. "
             + "Whatever you pick, each round gives you a " + half + "/" + count + " chance to win, "
             + half + "/" + count + " to lose and 1/" + count + " to draw.";
    }

    private string DescribeMove(int index, List<string> moves)
    {
        List<int> beaten = _rules.GetBeatenMoves(index, moves.Count);
        List<int> beatenBy = _rules.GetMovesBeating(index, moves.Count);
        return moves[index] + " beats " + JoinMoves(beaten, moves) + " and loses to " + JoinMoves(beatenBy, moves) + ".";
    }

    private string JoinMoves(List<int> indexes, List<string> moves)
    {
        StringBuilder result = new StringBuilder();
        for (int i = 0; i < indexes.Count; i++)
        {
            if (i > 0)
            {
                if (i == indexes.Count - 1)
                {
                    result.Append(" and ");
                }
                else
                {
                    result.Append(", ");
                }
            }
            result.Append(moves[indexes[i]]);
        }
        return result.ToString();
    }

    private List<Mention> FindMentions(string text, List<string> moves)
    {
        List<Mention> mentions = new List<Mention>();
        for (int i = 0; i < moves.Count; i++)
        {
            int position = FindWord(text, moves[i].ToLowerInvariant());
            if (position >= 0)
            {
                Mention mention = new Mention();
                mention.MoveIndex = i;
                mention.Position = position;
                mentions.Add(mention);
            }
        }

        for (int i = 1; i < mentions.Count; i++)
        {
            Mention current = mentions[i];
            int j = i - 1;
            while (j >= 0 && mentions[j].Position > current.Position)
            {
                mentions[j + 1] = mentions[j];
                j--;
            }
            mentions[j + 1] = current;
        }
        return mentions;
    }

    private int FindWord(string text, string word)
    {
        int start = 0;
        while (start <= text.Length - word.Length)
        {
            int position = text.IndexOf(word, start, StringComparison.Ordinal);
            if (position < 0)
            {
                return -1;
            }

            bool leftOk = position == 0 || !char.IsLetterOrDigit(text[position - 1]);
            int end = position + word.Length;
            bool rightOk = end >= text.Length || !char.IsLetterOrDigit(text[end]);
            if (leftOk && rightOk)
            {
                return position;
            }
            start = position + 1;
        }
        return -1;
    }

    private int FindStem(string text, string[] stems)
    {
        int best = -1;
        for (int i = 0; i < stems.Length; i++)
        {
            int position = text.IndexOf(stems[i], StringComparison.Ordinal);
            if (position >= 0 && (best < 0 || position < best))
            {
                best = position;
            }
        }
        return best;
    }

    private bool ContainsAny(string text, string[] parts)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            if (text.Contains(parts[i]))
            {
                return true;
            }
        }
        return false;
    }
}
