# EmbArch

**EmbArch** is a desktop application built with **C#, WPF, and .NET 8.0**, designed to help firmware engineers **understand, analyze, and document complex C/C++ embedded firmware architectures**.

The long-term vision of EmbArch is to become a **firmware-first architecture analysis and exploration platform**, tailored to the realities of embedded systems: large RTOS-based codebases, strict layering (Core / Middleware / Drivers), hardware dependencies, and safety-critical constraints.

EmbArch aims to bridge the gap between **firmware code**, **software architecture**, and eventually **hardware schematics**, enabling deeper analysis, innovative debugging workflows, and AI-assisted firmware development.

---

## Motivation

Firmware engineers frequently work on large, long-lived codebases where:

- Architectural knowledge is fragmented or undocumented
- Documentation is expensive to create and quickly becomes outdated
- Existing tools lack embedded-system awareness
- Hardware, RTOS, and software architecture are treated as separate concerns

EmbArch exists to address these problems by:

1. Accelerating the creation of professional architectural documentation
2. Revealing architectural and structural weaknesses in firmware codebases
3. Providing innovative, firmware-centric analysis and debugging tools
4. *(Future)* Enabling AI agents to reason about firmware using accurate architectural and hardware context

---

## Current State (Alpha)

EmbArch is currently in a very early **Alpha / first-commit** stage.  
This version focuses on establishing a strong **GUI, workspace, and analysis foundation** rather than feature completeness.

### What Works Today

- Desktop GUI application (Windows)
- Workspace system integrated directly into firmware project folders
- Static analysis of C and C++ source code
- **Alpha Analysis** (first analysis level):
  - UML-style structural modeling
  - Detection and representation of:
    - C modules
    - C++ classes
    - Functions
  - Logical classification into:
    - **Core**
    - **Middleware**
    - **Drivers**
    - (Folder-based by default, fully user-overridable)
- Interactive **graph view**:
  - Visual nodes for modules and classes
  - Drag-and-arrange exploration of firmware architecture

### What This Version Is Not

- Not production-ready
- Not feature-complete
- Not representative of the final analytical depth of the project

This release should be viewed as a **technical and architectural baseline**, not as a finished tool.

---

## Architectural Philosophy

EmbArch is built around the concept of **Analyses**.

- The firmware codebase is transformed into internal representations called *analyses*
- Each analysis operates at a defined abstraction level
- The current **Alpha Analysis** focuses on UML-like structural modeling
- Future analyses will extend this foundation

The architecture is intentionally designed to be:

- **Toolchain-agnostic**
- **Extensible**
- **Firmware-aware**, rather than compiler- or IDE-centric

The internal core is structured so it can eventually evolve into a **standalone analysis API**, independent of the GUI.

---

## Roadmap (High-Level)

Planned future milestones include, but are not limited to:

- Advanced static analysis:
  - Architectural rule violations
  - Rogue or mislayered functions
  - Dependency and coupling analysis
- RTOS-aware analysis:
  - Task, ISR, and synchronization modeling
  - Runtime and scheduling insights
- Hardware integration:
  - Import of electronic schematics
  - Explicit hardware–software relationship modeling
- Architecture-driven debugging concepts
- AI integration:
  - Generation of structured context/prompts for AI agents
  - Firmware or proof-of-concept generation from architecture and schematics

The exact scope and implementation of these features will evolve as the project matures.

---

## Platform Support

- **Current**: Windows (WPF)
- **Planned**: Linux
- Desktop GUI only  
  *(The core is designed to become a standalone API in a later milestone)*

---

## Language Support

- C and C++ firmware projects
- Currently modeled:
  - Classes
  - Functions
- Intended support:
  - Inline assembly
  - ASM files
  - Macros
- The goal is to support all C/C++ standards commonly used in embedded systems

---

## Project Status & Contributions

EmbArch currently serves as a **personal exploratory project**, with the intention to evolve into a **long-term open-source platform**.

- License: **MIT**
- Contributions are welcome
- The architecture is still evolving and subject to significant changes

Early feedback, experimentation, and architectural discussion are encouraged.

---

## Disclaimer

EmbArch is a **vision-driven project**.

Its current feature set represents only a small fraction of its intended scope, and the final form of the project may differ significantly from today’s implementation.
