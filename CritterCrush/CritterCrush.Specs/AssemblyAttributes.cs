// Written by `write-specs` (WolverineFx.Bobcat.EventModel). Nothing regenerates this file.

using Bobcat;
using Microsoft.AspNetCore.Mvc.Testing;

// The model these specifications contribute slices to. Event Model sources merge by model name, and the
// application's is its Wolverine ServiceName, so this must say the same or the slices float off on their own.
[assembly: EventModelName("CritterCrush")]

#if !HOST_POOL
// Every specification resets the event store before it runs, so they run one at a time.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]
#else
// The HostPool configuration: every test class is its own collection, and as many run at once as the pool has
// hosts, each specification on a host (and a database) of its own. See TestSupport.cs.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.Collections, MaxThreads = CritterCrush.Specs.AppFixture.PoolSize)]
[assembly: AssemblyFixture(typeof(CritterCrush.Specs.AppFixture))]
#endif

// Where the application's content root is, for Alba's WebApplicationFactory: relative to this project's
// bin/<configuration>/<framework>/ folder, and used only when the marker file is really there, so a
// different output layout falls back to the factory's own search.
[assembly: WebApplicationFactoryContentRoot("CritterCrush", "../../../../CritterCrush", "CritterCrush.csproj", "1")]
