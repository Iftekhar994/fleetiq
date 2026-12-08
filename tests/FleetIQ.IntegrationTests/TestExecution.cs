// Provisioning requires an empty user table. Existing HTTP fixtures commit temporarily across scopes.
// Serialize classes in this assembly; the concurrency test explicitly runs its own independent scopes.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
