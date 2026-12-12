# Country address extensions demo

The example uses the core, Great Britain and Czechia packages from Addressing 2.2.0 on NuGet.org.

This .NET 10 console application demonstrates ordinary addresses, optional typed GB/CZ components, structural validation, pattern matching, raw-input rejection, application-specific extension checks and formatting independence. All identifiers are synthetic; no relationship with a real address is asserted. After restore it runs offline, with no services or address datasets.

Run these commands from the repository root.

```powershell
dotnet restore samples/CountryAddressExtensionsDemo --configfile NuGet.Config
dotnet run --project samples/CountryAddressExtensionsDemo -c Release --no-restore
```

The application throws and exits unsuccessfully if an assertion fails. Successful output ends with `All extension, formatting and DTO round-trip assertions passed.` It checks GB and CZ, null and empty extensions, canonical values, country matching, malformed input and identical formatted strings across both output styles, including deliberately inconsistent numbering.

## Three mapping choices

* `UprnRow` keeps the six postal fields and a nullable canonical UPRN. A missing value means none was supplied. UDPRN is discarded and an empty extension becomes null. See the [SQL example](../../docs/address-extensions.md#store-only-what-the-application-needs).
* `CzechRow` preserves selected components including house kind. Canonical values can differ from input spelling. The mismatched printed number remains unchanged. This example does not check RÚIAN allocation or implement the full interchange schema.
* `SyntheticGbReply` models a fictional GB feed with one or two lines, town, postcode, a location key (UPRN) and a delivery key (UDPRN). Only its location key treats blank or zero as missing. Excess lines fail explicitly.

## JSON contract

`AddressDto` carries the six common scalar fields and a nullable `ExtensionDto`. `JsonDerivedType` explicitly registers only `GB` and `CZ` under `kind`. GB stores canonical UPRN/UDPRN strings. CZ stores the canonical address-point string, integer number components, optional suffix and `descriptive`/`evidential` house kind. A null extension remains null; empty known extensions retain their type. Direct Address serialisation is not used for persistence.

Mapping rejects unknown discriminator values, country mismatches, suffix-only orientation data, incomplete house-number pairs and unsupported runtime extension types. The assertions cover each rejection. This is an application-owned wire schema, not a library-wide serializer contract. No CLR type names are accepted from JSON.

See the [typed extension guide](../../docs/address-extensions.md), [GB package](../../docs/packages/ISOCodex.Addressing.GreatBritain.md) and [Czechia package](../../docs/packages/ISOCodex.Addressing.Czechia.md). Profiles still describe base fields; extension data never rewrites postal text.
