using System.Text.RegularExpressions;

namespace SchoolLibrary.Application.Validation;

/// <summary>Помощни функции за почистване на въведен текст.</summary>
internal static class Text
{
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    /// <summary>Премахва интервалите в краищата и сменя няколко поредни интервала с един.</summary>
    public static string Clean(string? value) =>
        value is null ? string.Empty : Whitespace.Replace(value.Trim(), " ");

    /// <summary>Като <see cref="Clean"/>, но празен текст става null.</summary>
    public static string? CleanOptional(string? value)
    {
        var cleaned = Clean(value);
        return cleaned.Length == 0 ? null : cleaned;
    }
}
