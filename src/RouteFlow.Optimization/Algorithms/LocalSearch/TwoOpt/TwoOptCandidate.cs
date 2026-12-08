using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Algorithms.LocalSearch.TwoOpt;

public record TwoOptCandidate(IReadOnlyList<Order> Orders, long Distance, RouteSchedule RouteSchedule);