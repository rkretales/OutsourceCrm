# SLA time is calculated from a request's status history, not stored as a running counter

SLA targets run around the clock (24/7). The clock pauses while a request is *Waiting on client*. Elapsed time is never stored: it is calculated on demand by replaying the request's status changes against `TimeProvider`'s current time. A priority change re-evaluates the targets from the original creation time, so downgrading a request cannot erase a breach. A breach, once observed, is recorded on the request for reporting.

## Considered options

- **A stored counter updated by a background job**: drifts if the job stalls, and is hard to test.
- **Business-hours calendars**: realistic, but holidays, time zones and per-client hours add a lot of complexity. This is recorded as a non-goal.
