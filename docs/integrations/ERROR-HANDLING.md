# Error Classification, Retry & Dead-Letter Handling

- `DurableIntegrationQueueService.ScheduleRetryOrDeadLetterAsync` classifies errors using `IntegrationFailureCategory`:
  - **Transient (`Connection`, `RateLimit`)**: Retried with exponential backoff + random jitter up to `MaxRetries`.
  - **Uncertain Financial Outcome (`UncertainOutcome`)**: Transitions to `AwaitingVerification` — never blindly retried to prevent duplicate SAP postings.
  - **Permanent (`Authentication`, `Mapping`, `Validation`, `BusinessRule`, `Permanent`)**: Immediately routed to `INT_IntegrationDeadLetters` for authorised operator review.
