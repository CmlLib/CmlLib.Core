# Quick Play IPv6 endpoints (#164)

When appending a custom port, bracket bare IPv6 literals so Minecraft can distinguish the port from the address. Use `Uri.CheckHostName` to classify the host and preserve its original spelling. Leave default-port addresses and separate legacy server arguments unchanged.

On Linux with .NET 10, the bare IPv6 case failed before the fix. All five `QuickPlayAddressTests` cases passed afterward, covering bare and bracketed IPv6, DNS, IPv4 and the default port. These tests generate arguments with a minimal 26.4 version fixture without launching Minecraft.
