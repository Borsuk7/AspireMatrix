---
name: matrix-spec-change
description: Specify, implement, or review an AspireMatrix behavior change with traceable acceptance scenarios.
---

Read specs/README.md. Locate the owning feature with rg in specs/ before copying specs/template.md. Keep existing scenario IDs stable. For a distributed change, name the service that owns each fact and the point at which each write becomes durable.

Trace the changed contract through the Minimal API route, Wolverine handler and relevant client. Turn each new decision or failure path into an observable assertion. Record the command, dependency requirements and any manual checks in the feature spec. Use specs/001-order-recovery/spec.md as a completed example.
