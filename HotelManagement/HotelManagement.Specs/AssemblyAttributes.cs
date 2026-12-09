using Bobcat;

// The model these specifications contribute slices to: the application's Wolverine ServiceName
[assembly: EventModelName("HotelManagement")]

// Every specification resets the event store before it runs, so they run one at a time
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]
