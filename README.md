# NoSuppressIldasm
A Visual Studio extension which allows the built-in VS C# decompiler to decompile modules with the SuppressIldasm attribute.

## Why?
Microsoft has [deprecated](https://learn.microsoft.com/en-us/dotnet/fundamentals/syslib-diagnostics/syslib0025) the SuppressIldasm attribute.

It was always more like a "don't decompile this module prettyplease!" than a real anti-decompilation technique.

Most decompilers already allow you to ignore this attribute. ILDasm doesn't even support it anymore. However, Visual Studio still respects that setting with [no way to turn it off](https://developercommunity.visualstudio.com/t/AddabilityforVisualStudiotoignoreSuppressIldasmAttribute/10745534).

## Installation
Download the .vsix from the Releases tab, install it into Visual Studio.

## Warning!
This extension abuses the VS extension system by patching a private method using [Harmony](https://github.com/pardeike/Harmony). This can break across VS versions!

## License
MIT
