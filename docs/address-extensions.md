# Typed address extensions

**Unreleased: planned for 2.2.0.** These APIs and the Czechia package are development work. The current public release remains 2.1.1. The [runnable sample](../samples/CountryAddressExtensionsDemo/README.md) requires the coordinated 2.2.0 packages before it can restore from NuGet.org.

An application may need a property identifier or national numbering components alongside a postal address. `Address.Extension` holds that supplementary data while the six common fields continue to describe the postal text. Construct `Address` directly; the original six-argument constructor remains available and sets `Extension` to null.

```csharp
public interface IAddressExtension
{
    CountryAlpha2Code CountryCode { get; }
}
```

The new overload takes `IAddressExtension? extension` as its required seventh argument. Null is normal absence. A known extension with every optional component null is also valid; choosing GB or CZ does not synthesise an extension. One address holds one extension.

| Package / namespace | Type | Getter-only properties |
| --- | --- | --- |
| `ISOCodex.Addressing` | `Address` | Existing six properties plus `IAddressExtension? Extension` |
| `ISOCodex.Addressing.GreatBritain` | `GBAddressExtension` | `CountryCode` fixed to GB, `Uprn? Uprn`, `Udprn? Udprn` |
| `ISOCodex.Addressing.Czechia` | `CZAddressExtension` | `CountryCode` fixed to CZ, `RuianAddressPointId? AddressPointId`, `CzechHouseNumber? HouseNumber`, `CzechOrientationNumber? OrientationNumber` |

Built-in extensions and their components are sealed immutable reference types. Third-party implementations must keep their country and all reachable state immutable too; the interface cannot enforce that. `Address` retains reference equality.

## Construction and registration

The following identifiers are synthetic. They do not assert an association with the example addresses.

```csharp
using ISOCodex.Addressing;
using ISOCodex.Addressing.Czechia;
using ISOCodex.Addressing.GreatBritain;
using ISOCodex.Addressing.Formatting;
using ISOCodex.Addressing.Validation;
using ISOCodex.Countries;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddAddressing().AddGreatBritainAddressing().AddCzechiaAddressing();
using var provider = services.BuildServiceProvider();
var validators = provider.GetRequiredService<IAddressValidatorFactory>();
var formatter = provider.GetRequiredService<IAddressFormatter>();

var gb = new Address("10 Downing Street", null, "London", null,
    new PostalCode("SW1A 2AA"), CountryAlpha2Code.Parse("GB"),
    new GBAddressExtension(Uprn.Parse("000123"), Udprn.Parse("456")));

var cz = new Address("Valdštejnské náměstí 17/4", null, "Praha 1", null,
    new PostalCode("11000"), CountryAlpha2Code.Parse("CZ"),
    new CZAddressExtension(RuianAddressPointId.Parse("000123"),
        new CzechHouseNumber(17, CzechHouseNumberKind.Descriptive),
        new CzechOrientationNumber(4, "A")));

var result = validators.GetValidator(cz.CountryCode).Validate(cz);
Console.WriteLine(formatter.Format(cz));
if (gb.Extension is GBAddressExtension identifiers)
    Console.WriteLine(identifiers.Udprn?.Value); // 00000456
```

Attaching `new CZAddressExtension()` to a GB address throws `ArgumentException` with `ParamName == "extension"`. An extension declaring a default or non-current country is rejected using the Countries registry. These checks apply when an extension is supplied; the legacy constructor's behaviour is retained.

## Identifier parsing

UPRN identifies an addressable location/property; UDPRN identifies a Royal Mail delivery-point record. They are independently optional, distinct types. Do not infer one from the other or assume a universal one-to-one mapping. GB is the ISO code used for the United Kingdom, including Northern Ireland. See the [OS AddressBase fields](https://docs.os.uk/os-downloads/products/addresses-and-names-portfolio/addressbase-premium/addressbase-premium-technical-specification/structured-data-types/delivery-point-address-type-28-record).

| Type | Accepted input | Canonical `Value` |
| --- | --- | --- |
| `Uprn` | 1–12 ASCII digits, positive | Leading zeros removed |
| `Udprn` | 1–8 ASCII digits, positive | Left-padded to eight digits |
| `RuianAddressPointId` | ASCII digits representing 1 through `long.MaxValue` | Unpadded invariant decimal |

Width limits for GB identifiers apply before removing zeros. All reject null, empty text, whitespace, signs, punctuation, non-ASCII numerals and all-zero input. RÚIAN overflow is rejected; its positive `long` bound is an implementation limit, not an official digit-count claim. Normalisation is library policy.

Each type exposes `Value`, `Parse`, `TryParse`, `IEquatable<T>`, `Equals`, `GetHashCode` and `ToString`. Equality uses the canonical string within that type only. `ToString()` returns `Value`. `Parse(null)` throws `ArgumentNullException`; malformed input throws `FormatException`. `TryParse` returns false with a null result for invalid or null input.

Use `TryParse` for raw input before constructing an address:

```csharp
string? rawUprn = "12 3";
if (!Uprn.TryParse(rawUprn, out var uprn))
    Console.WriteLine("Enter 1–12 ASCII digits representing a positive UPRN.");
else
    Console.WriteLine(new GBAddressExtension(uprn).Uprn!.Value);
```

## Czech numbering

RÚIAN `AddressPointId` identifies an address point, not a building or parcel. The [Czech government address specification](https://ofn.gov.cz/adresy/2020-07-01/) distinguishes the address-point identifier, house-number kind and orientation suffix. This library uses those concepts without adopting that specification's precedence or interchange model.

| Component | Meaning and library policy |
| --- | --- |
| `new CzechHouseNumber(number, kind)` | Number 1..9999 plus `Descriptive = 1` (číslo popisné, č.p.) or `Evidential = 2` (číslo evidenční, č.ev.) |
| `new CzechOrientationNumber(number, suffix)` | Orientation number (číslo orientační, č.o.), 1..9999, with an optional single ASCII letter |

The two house-number kinds are alternatives. Kind cannot be omitted; suffix cannot be represented without its orientation number. Uppercase suffix input becomes lowercase. Null means absent; empty text, digits, diacritics, whitespace and multiple characters are invalid. Invalid number or kind throws `ArgumentOutOfRangeException` naming its parameter; an invalid suffix throws `ArgumentException` naming `suffix`.

```csharp
var evidential = new CzechHouseNumber(23, CzechHouseNumberKind.Evidential);
var orientation = new CzechOrientationNumber(4, "A"); // Suffix == "a"
```

Both composites have equality and hashing over their two components. No arithmetic or slash-string parser is provided. Do not infer kind from plaque colour, parity, municipality or the order of numbers in text. The orientation range covers a broader numbering domain than some registers' 1..999 interchange restriction; this is not a strict RÚIAN interchange validator.

## Validation, formatting and forms

Stock validators check the documented postal rules. The constructor checks the country and typed values enforce their own syntax. A successful result says nothing about the contents of an unfamiliar extension, registry allocation, deliverability or whether an identifier belongs to this address. A bad postcode still produces the ordinary error.

For a GB import that requires a known payload, apply an explicit policy after postal validation. The preview's automatic rejection of unfamiliar payloads has been removed.

```csharp
var issues = validator.Validate(address).Issues.ToList();
AddressValidationIssues.AddUnsupportedExtensionIssue(
    issues, address, address.Extension is GBAddressExtension);
```

**Existing lines control display.** All country and generic formatters ignore extensions, including unknown extensions. They never print identifiers or derive, replace or append postal lines from numbering components. Otherwise equivalent addresses format identically even when the supplementary numbers disagree with `Line1`. Formatting remains available independently of validation.

The Czech formatter displays a recognised postcode as `123 45`, followed by two spaces and the city. It preserves city case and diacritics, includes nonblank `Line2`, and omits `StateOrProvince`. Malformed postcodes remain visible as supplied; missing components have no dangling separator. Stored postcode text is never changed. The [Czech Post layout guidance](https://www.ceskaposta.cz/en/rady-a-tipy/pri-podani/provedeni-a-uprava-adresni-strany-obalek-a-psani) describes postal-code spacing and placement.

Profiles continue to describe common fields only. Existing forms do not automatically acquire identifier or numbering controls. No new `AddressField` values or precedence options are introduced.

## Application-owned JSON and persistence

Do not rely on direct `Address` serialisation for a round trip. With default .NET 10 `System.Text.Json`, the 2.1.1 model's single constructor was selected, but its read-only value-type fields deserialised to default values. In 2.2.0 the two public constructors make direct deserialisation throw `NotSupportedException`. Serialisation adds `Extension` (null when absent); for a non-null extension the interface contract emits `CountryCode` but omits concrete identifier/numbering fields. Custom serializer settings or converters may behave differently.

Map the domain model to an application DTO before serialisation, and parse scalar fields when mapping back. The sample defines this wire contract:

```json
{
  "line1": "10 Downing Street",
  "line2": null,
  "city": "London",
  "stateOrProvince": null,
  "postalCode": "SW1A 2AA",
  "countryCode": "GB",
  "extension": { "kind": "GB", "uprn": "123", "udprn": "00000456" }
}
```

`AddressDto` contains six common scalar fields and a nullable `ExtensionDto`. Application classes `GbExtensionDto` and `CzExtensionDto` are registered with `[JsonDerivedType]` and the explicit `kind` discriminator (`GB` or `CZ`). Czech house kind is the stable string `descriptive` or `evidential`; identifiers use canonical strings and numbers use integers. Null extension stays null, and an all-null known extension retains its concrete type.

```csharp
var dto = AddressDto.FromDomain(gb);
var json = JsonSerializer.Serialize(dto, jsonOptions);
var reconstructed = JsonSerializer.Deserialize<AddressDto>(json, jsonOptions)!.ToDomain();
```

These types and `jsonOptions` live in the [sample application](../samples/CountryAddressExtensionsDemo/Program.cs), not the library. Mapping rejects unknown discriminators, country/discriminator mismatch, incomplete house-number pairs, suffix-only data and unsupported runtime extensions. It never silently drops supplied extension data. See [Microsoft's DTO polymorphism guidance](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/polymorphism). Assembly-qualified CLR type names are not a wire format.

## Migration

Existing source and compiled six-argument callers retain their constructor. Existing no-extension validation and formatting remain unchanged. Applications sending or storing JSON should review their wire contract for the new property and constructor ambiguity, then use explicit DTO mapping. No serializer package is added to the library.

Coordinates, geocoding, NL-specific fields, USRN/DPS/UMRRN, data downloads, address parsing and consistency matching are outside this release. The extension API does not add a factory, wrapper or automatic structured-address construction.

## Store only what the application needs

A UPRN identifies an addressable location and a UDPRN identifies a delivery point. A legal title concerns an interest in land. Postal text alone establishes none of these relationships. A workflow that only needs a location key can use `Uprn.Parse("123")` by itself.

The [runnable demo](../samples/CountryAddressExtensionsDemo/Program.cs) includes three synthetic workflows.

* **GB projection.** Store the six postal fields and one nullable identifier column. Write the canonical `Uprn.Value`. Null means the record supplied no UPRN. This projection drops UDPRN and reconstructs an empty extension as null. It rejects a stored UPRN for another country.
* **Czech import.** Preserve an address-point ID, a paired house number and kind, and an optional orientation number with its suffix. Canonicalisation can change padding or case. The sample deliberately keeps conflicting printed and structured numbers. It cannot establish correspondence and covers only selected RÚIAN components.
* **Provider import.** The fictional feed reserves a blank or zero location key for missing data. This convention belongs to the mapper. Extra lines cause an explicit failure. Store provenance, capture time and any evidence of matching separately from the address.

```sql
CREATE TABLE PostalAddress (
    Line1 nvarchar(200) NOT NULL, Line2 nvarchar(200) NULL,
    City nvarchar(100) NOT NULL, StateOrProvince nvarchar(100) NULL,
    PostalCode nvarchar(24) NOT NULL, CountryCode char(2) NOT NULL,
    Uprn varchar(12) NULL CHECK (Uprn IS NULL OR CountryCode = 'GB')
);
```

The full DTO rejects unrecognised schemas because it cannot preserve their data. Accepting an unfamiliar object for postal validation makes no promise about its serialisation.

Before adding a field, name the consumer workflow, authoritative scheme, entity and jurisdictions. Establish cardinality, syntax and uncertainties. Show a useful mapping and decide whether the data belongs in postal fields, a country extension, import metadata or an application property model.
