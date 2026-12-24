# Agent Instructions

This repository contains a universal **NIO firefly (蔚来萤火虫)** custom livery skill at [`skills/firefly-custom-livery/`](./skills/firefly-custom-livery/).

When the user asks to design, render, cut out sprites for, or verify a NIO firefly custom car wrap:
1. Read [`skills/firefly-custom-livery/SKILL.md`](./skills/firefly-custom-livery/SKILL.md) first, then load the relevant guides under `skills/firefly-custom-livery/references/`.
2. Use the native Windows PowerShell scripts under `skills/firefly-custom-livery/scripts/` and the C# core library `skills/firefly-custom-livery/resources/FireflyLiveryCore.cs`.
3. Never modify the outer `#ECEDF1` template background and always verify outputs with `Verify-FireflyMask.ps1`.
