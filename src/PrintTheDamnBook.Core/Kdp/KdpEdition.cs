using PrintTheDamnBook.Core.Dino;

namespace PrintTheDamnBook.Core.Kdp;

/// <summary>
/// The paperback's own month (Slice 52): the month the KDP files are built. It replaces the month and year of the book's credits, in one place, before any wording is built,
/// so the date line, the © year and the back cover credits all read it. The app's own back cover keeps the store book's date.
/// </summary>
public static class KdpEdition
{
    /// <summary>The credits with the build month and year; null stays null.</summary>
    public static DinoCredits? WithMonth(DinoCredits? credits, DateOnly month) => credits is null ? null : credits with { Year = month.Year, Month = month.Month };

    /// <summary>The book with its back cover's credits dated the build month.</summary>
    public static DinoBook WithMonth(DinoBook book, DateOnly month) =>
        book.BackCover is { Credits: not null } back ? book with { BackCover = back with { Credits = WithMonth(back.Credits, month) } } : book;
}
