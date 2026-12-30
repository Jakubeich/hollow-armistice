namespace HollowArmistice.Content;

/// <summary>Content error that always names the file and, when known, the field.</summary>
public sealed class ContentException(string file, string field, string problem)
    : Exception($"{file}{(field.Length > 0 ? " → " + field : "")}: {problem}")
{
    public readonly string File = file, Field = field, Problem = problem;
}
