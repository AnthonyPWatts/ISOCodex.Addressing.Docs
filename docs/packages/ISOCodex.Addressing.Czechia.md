# ISOCodex.Addressing.Czechia

**Unreleased: planned for 2.2.0.** Targets `netstandard2.0` for .NET Framework 4.7.2+ and modern .NET. The package is not yet available from public feeds.

## Installation and registration

Once 2.2.0 is published:

```powershell
dotnet add package ISOCodex.Addressing.Czechia --version 2.2.0
```

```csharp
using ISOCodex.Addressing.Czechia;
services.AddAddressing().AddCzechiaAddressing();
```

This registers `CZAddressValidator`, `CZAddressFormatter` and the Czech base-field profile through the existing services. Ordinary six-argument addresses require no extension.

## Postal behaviour

The validator requires Line1, City, PostalCode and country CZ. After trimming outer whitespace for validation only, postcode shape is five ASCII digits, compact or with exactly one ordinary space after the first three: `11000` or `110 00`. It does not check allocation or deliverability. StateOrProvince is optional and unvalidated.

The formatter retains supplied address lines, displays recognised postcodes as `123 45`, and joins postcode and city with two spaces. It preserves city case and diacritics, omits StateOrProvince and honours country/single-line/separator options. Malformed postcodes remain visible; stored text is not changed.

```text
Valdštejnské náměstí 17/4
110 00  Praha 1
Czechia
```

The profile fields are AddressLine1 (required, “Address line 1”), AddressLine2 (optional, “Address line 2”), Locality (required, “City / municipality”), PostalCode (required, “PSČ”) and Country (required, “Country”), in that order. Example postcode: `110 00`.

## Optional typed components

```csharp
// Synthetic identifier; no association with a real address is asserted.
var extension = new CZAddressExtension(
    addressPointId: RuianAddressPointId.Parse("000123"),
    houseNumber: new CzechHouseNumber(17, CzechHouseNumberKind.Descriptive),
    orientationNumber: new CzechOrientationNumber(4, "A"));
```

`CountryCode` is fixed to CZ. Each component is independently optional, including an entirely empty extension. `RuianAddressPointId` is an address-point code, not a building code: positive ASCII digits through `long.MaxValue`, canonicalised without leading zeros. It exposes Value, Parse/TryParse, canonical equality/hashing and ToString. The bound is a library limit, not a fixed official width.

`CzechHouseNumber` couples a number 1..9999 with `Descriptive = 1` (č.p.) or `Evidential = 2` (č.ev.). `CzechOrientationNumber` couples a number 1..9999 with a nullable single ASCII-letter suffix; uppercase becomes lowercase. Empty/invalid suffixes fail. Kind and suffix cannot exist independently of their corresponding numbers. The immutable composites compare both components. These are general supplementary components, not a strict RÚIAN interchange schema.

Stock validation checks postal fields independently of any extension. All formatters ignore extension data, including deliberately inconsistent numbering; Line1 and Line2 remain authoritative. There are no lookups or text association checks, and profiles contain no extension controls.

See the [typed extension guide](https://github.com/AnthonyPWatts/ISOCodex.Addressing.Docs/blob/main/docs/address-extensions.md) for parsing, country matching, synthetic examples and explicit DTO mapping. The [Czech government address concepts](https://ofn.gov.cz/adresy/2020-07-01/) distinguish address points and numbering components; normalisation and bounds above are library policies.
