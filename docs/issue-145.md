# Issue #145 — Windows collector selection

The [26.2 manifest](https://piston-meta.mojang.com/v1/packages/67246d4fb9982b9661316d589e2004fbcf2fefe1/26.2.json) uses the same Windows build for the G1 maximum and ZGC minimum in `default-user-jvm`. Treating the minimum as inclusive and the maximum as exclusive selects G1 below 10.0.17134 and ZGC starting at that build.

The evaluator stores the numeric range check in `isVersionRangeMatched` alongside the other OS checks. The review regression test confirms that a range with both bounds omitted matches even when the OS version is unknown. A bounded rule cannot match an unknown version or an invalid bound. The default process builder remains unchanged.

Before the fix, the public parser and evaluator selected both collectors in all five cases using a reduced 26.2 fixture. Afterward, all 68 focused OS tests passed on .NET 10 on Linux with simulated OS values, including builds 10240, 17134 and 22000. The netstandard2.0 build passed. No Windows or JVM launch was performed.
