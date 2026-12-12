# ISOCodex.Addressing.GreatBritain

Version 2.1.1 targets `netstandard2.0` for .NET Framework 4.7.2+ and modern .NET, replacing the redundant `netstandard2.1` asset. The matching core requires ISOCodex.Countries 1.1.1 or later.

Great Britain-specific extension package for `ISOCodex.Addressing`.

## Installation

```bash
dotnet add package ISOCodex.Addressing.GreatBritain
```

## Registration

```csharp
services.AddAddressing();
services.AddGreatBritainAddressing();
```

## What it provides

- `GB` validator registration.
- Great Britain address formatter.
- Great Britain address profile metadata for forms.
- UK postcode shape validation with internal case/spacing normalisation.

Validation is structural. It does not call external services and does not prove that an address exists or is deliverable. Counties are not required or validated by this package.

## Example

```csharp
using ISOCodex.Countries;

var address = new Address(
    "10 Downing Street",
    null,
    "London",
    null,
    new PostalCode("SW1A 2AA"),
    CountryAlpha2Code.Parse("GB"));
```

Formatted output:

```text
10 Downing Street
London
SW1A 2AA
United Kingdom
```

## Typed identifiers (unreleased 2.2.0)

`GBAddressExtension(Uprn? uprn = null, Udprn? udprn = null)` supplies independent optional identifiers and a fixed GB country code (United Kingdom, including Northern Ireland). Both identifiers, either identifier, or neither are valid.

```csharp
// Synthetic identifiers, not assertions about a real address.
var extension = new GBAddressExtension(Uprn.Parse("000123"), Udprn.Parse("456"));
var address = new Address("10 Downing Street", null, "London", null,
    new PostalCode("SW1A 2AA"), CountryAlpha2Code.Parse("GB"), extension);
```

`Uprn` and `Udprn` are distinct sealed immutable reference value objects. Each exposes Value, Parse/TryParse, canonical equality/hashing and ToString. UPRN accepts 1–12 positive ASCII digits and removes leading zeros; UDPRN accepts 1–8 positive ASCII digits and pads to eight digits. Width is checked before normalisation. Neither accepts whitespace, signs, punctuation, Unicode numerals or all-zero input. Parse(null) throws ArgumentNullException; malformed input throws FormatException; TryParse returns false/null for invalid input.

UPRN identifies an addressable location/property; UDPRN identifies a delivery-point record. No assignment, association or text consistency is checked. Stock validation checks postal fields only. Applications can require a GBAddressExtension separately. Formatting always uses the existing lines and ignores identifiers. Profiles remain base-field metadata.

See the [typed extension guide](https://github.com/AnthonyPWatts/ISOCodex.Addressing.Docs/blob/main/docs/address-extensions.md) for raw-input parsing, immutable custom extensions and application-owned DTO serialisation. No automatic Address round trip is promised.
