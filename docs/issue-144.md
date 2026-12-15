# Issue #144 – OS rule architecture matching

The evaluator converted only the context architecture. Apply the existing conversion
to both operands so `32` matches `x86` and `64` matches `x64` in either direction.
Other architecture strings retain their existing comparison behavior.

On Linux with .NET 10, four new cases failed before the fix. After the fix,
all 64 cases in `RulesEvaluatorArchitectureTests` and `RulesEvaluatorOSTest`
passed, including mismatched architectures. The full suite was not run.
