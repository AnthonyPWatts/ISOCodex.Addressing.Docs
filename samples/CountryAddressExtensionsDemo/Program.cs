using System.Text.Json;
using System.Text.Json.Serialization;
using ISOCodex.Addressing;
using ISOCodex.Addressing.Czechia;
using ISOCodex.Addressing.Formatting;
using ISOCodex.Addressing.GreatBritain;
using ISOCodex.Addressing.Validation;
using ISOCodex.Countries;
using Microsoft.Extensions.DependencyInjection;

// Every identifier below is synthetic. No association with a real address is asserted.
var services = new ServiceCollection();
services.AddAddressing().AddGreatBritainAddressing().AddCzechiaAddressing();
using var provider = services.BuildServiceProvider();
var validators = provider.GetRequiredService<IAddressValidatorFactory>();
var formatter = provider.GetRequiredService<IAddressFormatter>();
var gbCountry = CountryAlpha2Code.Parse("GB");
var czCountry = CountryAlpha2Code.Parse("CZ");
var plain = new Address("10 Downing Street", null, "London", null, new PostalCode("SW1A 2AA"), gbCountry);
var gb = new Address(plain.Line1, plain.Line2, plain.City, plain.StateOrProvince, plain.PostalCode, gbCountry,
    new GBAddressExtension(Uprn.Parse("000123"), Udprn.Parse("456")));
var cz = new Address("Valdštejnské náměstí 17/4", null, "Praha 1", null, new PostalCode("11000"), czCountry,
    new CZAddressExtension(RuianAddressPointId.Parse("000123"),
        new CzechHouseNumber(17, CzechHouseNumberKind.Descriptive), new CzechOrientationNumber(4, "A")));
var evidential = new CzechHouseNumber(23, CzechHouseNumberKind.Evidential);
Check(evidential.Kind == CzechHouseNumberKind.Evidential, "Evidential kind");
Check(plain.Extension == null, "Legacy construction has no extension");
foreach (var address in new[] { plain, gb, cz })
{
    Check(validators.GetValidator(address.CountryCode).Validate(address).IsValid, "Structural validation");
    Console.WriteLine(formatter.Format(address, new AddressFormatOptions { Style = AddressFormatStyle.SingleLine }));
}
if (gb.Extension is GBAddressExtension identifiers)
{
    Check(identifiers.Uprn!.Value == "123" && identifiers.Udprn!.Value == "00000456", "Canonical GB values");
    Console.WriteLine($"Synthetic identifiers: UPRN {identifiers.Uprn}; UDPRN {identifiers.Udprn}");
}
else throw new InvalidOperationException("Expected GB extension.");

Check(!Uprn.TryParse("12 3", out var malformed) && malformed == null, "Malformed raw input");
Expect<ArgumentException>(() => new Address(plain.Line1, null, plain.City, null, plain.PostalCode, gbCountry,
    new CZAddressExtension()), "Country mismatch");
var custom = new Address(plain.Line1, null, plain.City, null, new PostalCode("!"), gbCountry, new CustomGbExtension());
var issues = validators.GetValidator(gbCountry).Validate(custom).Issues;
Check(issues.Count == 1 && issues.Single().Code == "Address.PostalCode.Invalid", "Only the bad postcode fails");
var other = new Address(plain.Line1, null, plain.City, null, plain.PostalCode, gbCountry, new CustomGbExtension());
Check(validators.GetValidator(gbCountry).Validate(other).IsValid, "Postal validation ignores unfamiliar data");
var policyIssues = new List<AddressValidationIssue>();
AddressValidationIssues.AddUnsupportedExtensionIssue(policyIssues, other, other.Extension is GBAddressExtension);
Check(policyIssues.Single().Code == "Address.Extension.Unsupported", "Application requires a known type");
Check(!string.IsNullOrEmpty(formatter.Format(custom)), "Unknown extensions remain formattable");

var czPlain = new Address(cz.Line1, cz.Line2, cz.City, cz.StateOrProvince, cz.PostalCode, czCountry);
var disagreeing = new Address(cz.Line1, cz.Line2, cz.City, cz.StateOrProvince, cz.PostalCode, czCountry,
    new CZAddressExtension(houseNumber: new CzechHouseNumber(9999, CzechHouseNumberKind.Evidential),
        orientationNumber: new CzechOrientationNumber(9999, "Z")));
foreach (var style in new[] { AddressFormatStyle.MultiLine, AddressFormatStyle.SingleLine })
foreach (var includeCountry in new[] { false, true })
{
    var formatOptions = new AddressFormatOptions { Style = style, IncludeCountry = includeCountry, SingleLineSeparator = " | " };
    Check(formatter.Format(plain, formatOptions) == formatter.Format(gb, formatOptions), "GB formatting independence");
    Check(formatter.Format(czPlain, formatOptions) == formatter.Format(cz, formatOptions), "CZ formatting independence");
    Check(formatter.Format(cz, formatOptions) == formatter.Format(disagreeing, formatOptions), "Supplementary disagreement changes no output");
}

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
};
foreach (var address in new[] { plain, gb, cz, disagreeing,
    new Address(plain.Line1, null, plain.City, null, plain.PostalCode, gbCountry, new GBAddressExtension()),
    new Address(cz.Line1, null, cz.City, null, cz.PostalCode, czCountry, new CZAddressExtension()) })
{
    var dto = AddressDto.FromDomain(address);
    var json = JsonSerializer.Serialize(dto, jsonOptions);
    var restored = JsonSerializer.Deserialize<AddressDto>(json, jsonOptions)!.ToDomain();
    Check(address.CountryCode == restored.CountryCode, "Country round trip");
    Check(address.Extension?.GetType() == restored.Extension?.GetType(), "Null/concrete extension round trip");
    Check(json == JsonSerializer.Serialize(AddressDto.FromDomain(restored), jsonOptions), "Canonical component round trip");
    Check(formatter.Format(address) == formatter.Format(restored), "Postal fields round trip");
}
Console.WriteLine(JsonSerializer.Serialize(AddressDto.FromDomain(gb), jsonOptions));
Console.WriteLine(JsonSerializer.Serialize(AddressDto.FromDomain(cz), jsonOptions));

var gbDto = AddressDto.FromDomain(gb);
var czDto = AddressDto.FromDomain(cz);
Expect<JsonException>(() => JsonSerializer.Deserialize<AddressDto>(
    JsonSerializer.Serialize(gbDto, jsonOptions).Replace("\"kind\": \"GB\"", "\"kind\": \"UNKNOWN\""), jsonOptions), "Unknown discriminator");
Expect<JsonException>(() => JsonSerializer.Deserialize<AddressDto>(
    JsonSerializer.Serialize(gbDto, jsonOptions).Replace("\"uprn\"", "\"unexpected\""), jsonOptions), "Unknown supplied field");
Expect<ArgumentException>(() => (gbDto with { Extension = new CzExtensionDto() }).ToDomain(), "DTO country/discriminator mismatch");
Expect<ArgumentException>(() => (czDto with { Extension = new CzExtensionDto { OrientationSuffix = "a" } }).ToDomain(), "Suffix without number");
Expect<ArgumentException>(() => (czDto with { Extension = new CzExtensionDto { HouseNumber = 17 } }).ToDomain(), "House number without kind");
Expect<ArgumentException>(() => (czDto with { Extension = new CzExtensionDto { HouseKind = "descriptive" } }).ToDomain(), "Kind without house number");
Expect<ArgumentException>(() => (czDto with { Extension = new CzExtensionDto { HouseNumber = 17, HouseKind = "other" } }).ToDomain(), "Unknown house kind");
Expect<NotSupportedException>(() => AddressDto.FromDomain(custom), "Unsupported runtime extension");
Expect<NotSupportedException>(() => (gbDto with { Extension = new UnknownExtensionDto() }).ToDomain(), "Unsupported runtime DTO");
// The projection deliberately drops UDPRN. An empty extension and no extension share a row.
var selected = UprnRow.SelectUprn(gb);
Check(selected.UprnValue == "123" && selected.ToDomain().Extension is GBAddressExtension { Udprn: null },
    "Only the selected canonical UPRN survives");
Check(UprnRow.SelectUprn(selected.ToDomain()) == selected, "UPRN-only round trip");
var emptyGb = new Address(plain.Line1, null, plain.City, null, plain.PostalCode, gbCountry, new GBAddressExtension());
Check(UprnRow.SelectUprn(emptyGb) == UprnRow.SelectUprn(plain)
    && UprnRow.SelectUprn(plain).ToDomain().Extension == null, "No supplied UPRN");
Expect<ArgumentException>(() => (selected with { Country = "CZ" }).ToDomain(), "UPRN on a non-GB row");

// The structured house number deliberately disagrees with the printed line.
var row = new CzechRow("Example 17/4", null, "Praha 1", null, "11000", "CZ", "000123", 42, "descriptive", 9, "A");
var canonical = row with { AddressPointId = "123", Suffix = "a" };
Check(CzechRow.Export(row.Import()) == canonical, "Canonical structured import");
Check(formatter.Format(row.Import()).Contains("Example 17/4"), "Printed numbers remain authoritative");
var basic = new CzechRow("Example 23", null, "Praha 1", null, "11000", "CZ");
foreach (var fixture in new[] { basic, basic with { AddressPointId = "123" },
    basic with { House = 23, Kind = "evidential", Orientation = 1 }, canonical })
{
    Check(CzechRow.Export(fixture.Import()) == fixture, "Czech structured round trip");
}
Expect<ArgumentException>(() => (basic with { House = 1 }).Import(), "Missing kind");
Expect<ArgumentException>(() => (basic with { Kind = "descriptive" }).Import(), "Missing number");
Expect<ArgumentException>(() => (basic with { Suffix = "a" }).Import(), "Missing orientation");
Expect<ArgumentException>(() => (basic with { Country = "GB" }).Import(), "Wrong import country");

var reply = new SyntheticGbReply(["1 Example Lane", "Unit 2"], "Example", "SW1A 2AA", "000123", "456");
Check(reply.Import().Extension is GBAddressExtension { Uprn.Value: "123", Udprn.Value: "00000456" },
    "Independent provider keys");
foreach (var marker in new string?[] { null, " ", "0" })
    Check((reply with { LocationKey = marker }).Import().Extension is GBAddressExtension { Uprn: null },
        "Missing provider location key stays absent");
Expect<ArgumentException>(() => (reply with { Lines = ["One", "Two", "Three"] }).Import(), "Excess lines");
Console.WriteLine("All extension, formatting and DTO round-trip assertions passed.");

static void Check(bool condition, string scenario)
{
    if (!condition) throw new InvalidOperationException(scenario);
}

static void Expect<TException>(Action action, string scenario) where TException : Exception
{
    try { action(); }
    catch (TException) { return; }
    throw new InvalidOperationException("Expected " + typeof(TException).Name + ": " + scenario);
}

internal sealed class CustomGbExtension : IAddressExtension
{
    public CountryAlpha2Code CountryCode { get; } = CountryAlpha2Code.Parse("GB");
}

// This wire schema belongs to this application, not ISOCodex.Addressing.
public sealed record AddressDto(string Line1, string? Line2, string City, string? StateOrProvince,
    string PostalCode, string CountryCode, ExtensionDto? Extension)
{
    public static AddressDto FromDomain(Address address) => new(address.Line1, address.Line2, address.City,
        address.StateOrProvince, address.PostalCode.Code, address.CountryCode.Value, address.Extension switch
        {
            null => null,
            GBAddressExtension gb => new GbExtensionDto { Uprn = gb.Uprn?.Value, Udprn = gb.Udprn?.Value },
            CZAddressExtension cz => new CzExtensionDto
            {
                AddressPointId = cz.AddressPointId?.Value,
                HouseNumber = cz.HouseNumber?.Number,
                HouseKind = cz.HouseNumber?.Kind switch
                {
                    null => null,
                    CzechHouseNumberKind.Descriptive => "descriptive",
                    CzechHouseNumberKind.Evidential => "evidential",
                    _ => throw new ArgumentException("Unknown house kind.")
                },
                OrientationNumber = cz.OrientationNumber?.Number,
                OrientationSuffix = cz.OrientationNumber?.Suffix
            },
            _ => throw new NotSupportedException("Cannot serialise an unsupported extension without losing data.")
        });

    public Address ToDomain()
    {
        var country = CountryAlpha2Code.Parse(CountryCode);
        IAddressExtension? extension = Extension switch
        {
            null => null,
            GbExtensionDto gb => new GBAddressExtension(
                gb.Uprn == null ? null : Uprn.Parse(gb.Uprn),
                gb.Udprn == null ? null : Udprn.Parse(gb.Udprn)),
            CzExtensionDto cz => cz.ToDomain(),
            _ => throw new NotSupportedException("Unsupported extension DTO.")
        };
        // The Address constructor enforces the country/discriminator match.
        return new Address(Line1, Line2, City, StateOrProvince, new PostalCode(PostalCode), country, extension);
    }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(GbExtensionDto), "GB")]
[JsonDerivedType(typeof(CzExtensionDto), "CZ")]
public abstract class ExtensionDto;

public sealed class GbExtensionDto : ExtensionDto
{
    public string? Uprn { get; init; }
    public string? Udprn { get; init; }
}

public sealed class CzExtensionDto : ExtensionDto
{
    public string? AddressPointId { get; init; }
    public int? HouseNumber { get; init; }
    public string? HouseKind { get; init; }
    public int? OrientationNumber { get; init; }
    public string? OrientationSuffix { get; init; }

    internal CZAddressExtension ToDomain()
    {
        if (HouseNumber.HasValue != (HouseKind != null))
            throw new ArgumentException("House number and kind must be supplied together.");
        if (!OrientationNumber.HasValue && OrientationSuffix != null)
            throw new ArgumentException("Orientation suffix requires its number.");
        CzechHouseNumber? house = null;
        if (HouseNumber.HasValue)
        {
            var kind = HouseKind switch
            {
                "descriptive" => CzechHouseNumberKind.Descriptive,
                "evidential" => CzechHouseNumberKind.Evidential,
                _ => throw new ArgumentException("Unknown house kind.")
            };
            house = new CzechHouseNumber(HouseNumber.Value, kind);
        }
        return new CZAddressExtension(AddressPointId == null ? null : RuianAddressPointId.Parse(AddressPointId), house,
            OrientationNumber.HasValue ? new CzechOrientationNumber(OrientationNumber.Value, OrientationSuffix) : null);
    }
}

internal sealed class UnknownExtensionDto : ExtensionDto;


// This application stores only one optional identifier, even when a source row has more.
internal sealed record UprnRow(string Line1, string? Line2, string City, string? Region,
    string Postcode, string Country, string? UprnValue)
{
    public static UprnRow SelectUprn(Address address) => new(address.Line1, address.Line2, address.City,
        address.StateOrProvince, address.PostalCode.Code, address.CountryCode.Value,
        (address.Extension as GBAddressExtension)?.Uprn?.Value);

    public Address ToDomain() => new(Line1, Line2, City, Region, new PostalCode(Postcode),
        CountryAlpha2Code.Parse(Country), UprnValue == null ? null : new GBAddressExtension(Uprn.Parse(UprnValue)));
}

// Reuse the wire mapper for dependent pairs and domain validation.
internal sealed record CzechRow(string Line1, string? Line2, string City, string? Region,
    string Postcode, string Country, string? AddressPointId = null, int? House = null,
    string? Kind = null, int? Orientation = null, string? Suffix = null)
{
    public Address Import()
    {
        if (Country != "CZ") throw new ArgumentException("Expected a Czech row.");
        var empty = AddressPointId == null && House == null && Kind == null && Orientation == null && Suffix == null;
        var fields = empty ? null : new CzExtensionDto
        {
            AddressPointId = AddressPointId, HouseNumber = House, HouseKind = Kind,
            OrientationNumber = Orientation, OrientationSuffix = Suffix
        };
        return new AddressDto(Line1, Line2, City, Region, Postcode, Country, fields).ToDomain();
    }

    public static CzechRow Export(Address address)
    {
        var dto = AddressDto.FromDomain(address);
        if (dto.CountryCode != "CZ") throw new ArgumentException("Expected a Czech address.");
        var fields = (CzExtensionDto?)dto.Extension;
        return new CzechRow(dto.Line1, dto.Line2, dto.City, dto.StateOrProvince, dto.PostalCode,
            dto.CountryCode, fields?.AddressPointId, fields?.HouseNumber, fields?.HouseKind,
            fields?.OrientationNumber, fields?.OrientationSuffix);
    }
}

// Fictional GB feed. Only LocationKey reserves blank and "0" for absence.
internal sealed record SyntheticGbReply(string[] Lines, string Town, string Postcode,
    string? LocationKey, string? DeliveryKey)
{
    public Address Import()
    {
        if (Lines.Length is < 1 or > 2)
            throw new ArgumentException("Cannot preserve the supplied postal lines. Expected one or two.");
        var location = string.IsNullOrWhiteSpace(LocationKey) || LocationKey == "0" ? null : Uprn.Parse(LocationKey);
        var delivery = DeliveryKey == null ? null : Udprn.Parse(DeliveryKey);
        return new Address(Lines[0], Lines.ElementAtOrDefault(1), Town, null, new PostalCode(Postcode),
            CountryAlpha2Code.Parse("GB"), new GBAddressExtension(location, delivery));
    }
}
