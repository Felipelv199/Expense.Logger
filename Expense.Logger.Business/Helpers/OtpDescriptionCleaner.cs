using System.Text.RegularExpressions;

namespace Expense.Logger.Business.Helpers;

public record CleanedDescription(string Reference, string Name, string Description, string Iban);

/// <summary>
/// Turns the raw "Referentni broj i opis transakcije" text of an OTP banka row into a reference,
/// a short name and a sanitised description. IBANs, payment references, card blocks and
/// authorization codes never survive in the output (the IBAN is returned separately for internal use only).
/// </summary>
public static partial class OtpDescriptionCleaner
{
    private const string CardPurchasePrefix = "POS kup.";

    private const string AtmPrefix = "Bankomat";

    private const string FeePrefix = "Naknada";

    [GeneratedRegex(@"^\s*(\d+),\s*")]
    private static partial Regex ReferenceRegex();

    [GeneratedRegex(@"\bHR\d{19}\b")]
    private static partial Regex IbanRegex();

    // An IBAN with the payment model (HR00) and payment reference that may follow it.
    [GeneratedRegex(@"\bHR\d{19}\b(?:\s+HR\d{2}\b)?(?:\s+\d[\d-]*)?")]
    private static partial Regex IbanWithPaymentReferenceRegex();

    // (dd.mm.,ACode:...,Kart:...)
    [GeneratedRegex(@"\(\s*\d{2}\.\d{2}\.[^)]*\)")]
    private static partial Regex CardBlockRegex();

    // 12,30EUR/12,30EUR
    [GeneratedRegex(@"[\d.]+,\d{2}\s?[A-Z]{3}\s?/\s?[\d.]+,\d{2}\s?[A-Z]{3}")]
    private static partial Regex AmountEchoRegex();

    [GeneratedRegex(@"\b(?:ACode|Kart):\S*", RegexOptions.IgnoreCase)]
    private static partial Regex CardCodeRegex();

    // Masked (123456******1234) or plain (13-19 digits) card numbers.
    [GeneratedRegex(@"\b\d{4,6}\*{4,}\d{4}\b|\b(?:\d[ -]?){12,18}\d\b")]
    private static partial Regex CardNumberRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[\s\-,;:]+$")]
    private static partial Regex TrailingSeparatorsRegex();

    // "REVOLUT**1234*": nothing after the processor stars, so the processor is the name.
    [GeneratedRegex(@"^([A-Za-z0-9 ]+?)\*+\d*\*?$")]
    private static partial Regex ProcessorOnlyRegex();

    // "M2P*SAMPLE CAFE": drop the processor prefix.
    [GeneratedRegex(@"^[A-Za-z0-9]+\*+\d*\*?(.+)$")]
    private static partial Regex ProcessorPrefixRegex();

    public static CleanedDescription Clean(string raw)
    {
        var text = Collapse(raw ?? string.Empty);

        var referenceMatch = ReferenceRegex().Match(text);
        var reference = referenceMatch.Success ? referenceMatch.Groups[1].Value : null;

        if (referenceMatch.Success)
            text = text[referenceMatch.Length..];

        var ibanMatch = IbanRegex().Match(text);
        var iban = ibanMatch.Success ? ibanMatch.Value : null;
        var beforeIban = ibanMatch.Success ? Trim(text[..ibanMatch.Index]) : null;

        var description = Sanitise(text);
        var name = BuildName(description, beforeIban);

        return new CleanedDescription(reference, name, description, iban);
    }

    private static string Sanitise(string text)
    {
        text = IbanWithPaymentReferenceRegex().Replace(text, " ");
        text = CardBlockRegex().Replace(text, " ");
        text = AmountEchoRegex().Replace(text, " ");
        text = CardCodeRegex().Replace(text, " ");
        text = CardNumberRegex().Replace(text, " ");

        return Trim(Collapse(text));
    }

    private static string BuildName(string description, string beforeIban)
    {
        if (description.StartsWith(CardPurchasePrefix, StringComparison.OrdinalIgnoreCase))
            return CardPurchaseName(description);

        if (description.StartsWith(AtmPrefix, StringComparison.OrdinalIgnoreCase))
            return Trim(description.Split('/')[0]);

        if (description.StartsWith(FeePrefix, StringComparison.OrdinalIgnoreCase))
            return description;

        return string.IsNullOrWhiteSpace(beforeIban) ? description : beforeIban;
    }

    private static string CardPurchaseName(string description)
    {
        var merchant = Trim(description[CardPurchasePrefix.Length..].Split('/')[0]);

        var processorOnly = ProcessorOnlyRegex().Match(merchant);
        if (processorOnly.Success)
            return processorOnly.Groups[1].Value.Trim();

        var prefixed = ProcessorPrefixRegex().Match(merchant);

        return prefixed.Success ? prefixed.Groups[1].Value.Trim() : merchant;
    }

    private static string Collapse(string text) => WhitespaceRegex().Replace(text, " ").Trim();

    private static string Trim(string text) => TrailingSeparatorsRegex().Replace(text, string.Empty).Trim();
}
