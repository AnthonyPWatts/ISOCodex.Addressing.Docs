# Package compatibility

The December 2026 release includes [Countries 1.1.2](https://www.nuget.org/packages/ISOCodex.Countries/1.1.2), [Addressing 2.2.0](https://www.nuget.org/packages/ISOCodex.Addressing/2.2.0) and [Currency 1.1.2](https://www.nuget.org/packages/ISOCodex.Currency/1.1.2). Update each family you use. Cross-package dependencies retain their earlier minimum versions.

| Packages | Supported applications |
| --- | --- |
| Countries | .NET Framework 4.7.2+ and modern .NET; includes Standard 2.0 and .NET 8 assets |
| Addressing core and 12 country packs | .NET Framework 4.7.2+ and modern .NET through Standard 2.0 |
| Currency core, Addressing/Countries bridges, Dapper, exchange abstractions, both JSON adapters and validation | .NET Framework 4.7.2+ and modern .NET through Standard 2.0 |
| Currency.AspNetCore | Use .NET 10 with the `net9.0` asset. Classic ASP.NET is unsupported. |
| Currency.EntityFrameworkCore | .NET 10 / EF Core 10; does not support EF6 |
| Currency.Analyzers | Roslyn 5.3+ compiler host, independently of the application target |

Microsoft support for .NET 9 ended on [10 November 2026](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core). The .NET 9 tests check backwards compatibility.

Framework executables should enable `AutoGenerateBindingRedirects` and `GenerateBindingRedirectsOutputType`.

## Verification and limits

The Windows check ran 764 solution tests and 27 HTTP tests against the packaged adapter. It inspected all 25 packages and ran nine consumer applications targeting `net472`, `net48` and `net10.0`. The Framework tests used the installed .NET Framework 4.8.1 runtime for both targets.

A separate console demo for the September release restored six published ISOCodex packages directly from NuGet.org and passed 16 checks per target for net462 and net472: country lookup/JSON, address profiles/validation/formatting for Spain, France and Ireland, and money arithmetic/precision. NuGet correctly rejected its plain net46 target.

The net462 experiment does not lower the supported 4.7.2 floor, prove execution on an original 4.6.2 runtime, or establish compatibility for every optional adapter. Framework 3.5 is not supported.

Runnable consumer examples are available in the public repositories: see [this repository's samples](../samples/README.md), the [address-form demo](https://github.com/AnthonyPWatts/ISOCodex.Addressing.Docs/tree/main/samples/DynamicAddressFormDemo) and the [Framework verifier](https://github.com/AnthonyPWatts/ISOCodex.Addressing.Docs/tree/main/samples/FrameworkCompatibilityDemo). They restore released packages from NuGet.org; their public verification workflows need no private source access. Library implementation and internal development tests remain in the private repositories.

Earlier package versions do not gain the new targets retrospectively. Refer to [Microsoft's .NET Standard guidance](https://learn.microsoft.com/en-us/dotnet/standard/net-standard) for the Framework platform boundary.

## Upgrading to Addressing 2.2.0

A caller compiled against 2.1.1 can still use the six-argument `Address` constructor. The new overload changes default System.Text.Json deserialisation. It now throws `NotSupportedException` because the serializer cannot choose between the two constructors. In 2.1.1 it could silently lose the postal code and country.

Use an explicit DTO to preserve the postal values and concrete extension fields. See the [typed extension guide](address-extensions.md) and [runnable mapping example](../samples/CountryAddressExtensionsDemo/README.md).
