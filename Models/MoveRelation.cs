namespace MoveGame.Models;

public class MoveRelation
{
    public string Move { get; set; } = "";
    public List<string> Beats { get; set; } = new List<string>();
    public List<string> LosesTo { get; set; } = new List<string>();
}
