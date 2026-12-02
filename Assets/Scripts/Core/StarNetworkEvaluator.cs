using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarDrifter.Core
{
    /// <summary>
    /// Lightweight immutable star descriptor used by the pure logic evaluator.
    /// </summary>
    public readonly struct StarEvalNode
    {
        public readonly int Index;
        public readonly StarType Type;
        public readonly Vector2 Position;
        public readonly bool StartLit;

        public StarEvalNode(int index, StarType type, Vector2 position, bool startLit)
        {
            Index = index;
            Type = type;
            Position = position;
            StartLit = startLit;
        }
    }

    /// <summary>
    /// Directed upward link between two star indices.
    /// </summary>
    [Serializable]
    public struct LinkEdge : IEquatable<LinkEdge>
    {
        public int FromIndex;
        public int ToIndex;

        public LinkEdge(int fromIndex, int toIndex)
        {
            FromIndex = fromIndex;
            ToIndex = toIndex;
        }

        public bool Equals(LinkEdge other) => FromIndex == other.FromIndex && ToIndex == other.ToIndex;
        public override bool Equals(object obj) => obj is LinkEdge other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(FromIndex, ToIndex);
    }

    /// <summary>
    /// Result of a full bottom-to-top network evaluation pass.
    /// </summary>
    public sealed class NetworkEvalResult
    {
        public bool[] StarLit { get; }
        public bool[] PulsarLatched { get; }
        public bool[] LinkCarryingLight { get; }
        public int[] IncomingCounts { get; }
        public bool TargetLit { get; }

        public NetworkEvalResult(
            bool[] starLit,
            bool[] pulsarLatched,
            bool[] linkCarryingLight,
            int[] incomingCounts,
            bool targetLit)
        {
            StarLit = starLit;
            PulsarLatched = pulsarLatched;
            LinkCarryingLight = linkCarryingLight;
            IncomingCounts = incomingCounts;
            TargetLit = targetLit;
        }
    }

    /// <summary>
    /// Pure C# evaluator for Star Drifter's bottom-to-top star network rules.
    /// </summary>
    public static class StarNetworkEvaluator
    {
        public const float UpwardEpsilon = 0.0001f;
        public const float IntermediateStarClearance = 0.35f;

        /// <summary>
        /// Maximum incoming connections allowed by GDD Section 3.1 &amp; 3.3.
        /// </summary>
        public static int GetMaxInputs(StarType type)
        {
            return type switch
            {
                StarType.Source => 0,
                StarType.Simple => 2,
                StarType.Dual => 2,
                StarType.Contrary => 2,
                StarType.Eclipse => 1,
                StarType.Pulsar => 1,
                StarType.Target => 1,
                _ => 0
            };
        }

        /// <summary>
        /// Validates whether a candidate link from -> to satisfies all GDD rules.
        /// </summary>
        public static LinkRejectionReason ValidateLink(
            IReadOnlyList<StarEvalNode> nodes,
            IReadOnlyList<LinkEdge> existingLinks,
            int fromIndex,
            int toIndex,
            int lineBudget,
            float maxLinkDistance)
        {
            if (fromIndex == toIndex)
            {
                return LinkRejectionReason.SameStar;
            }

            if (fromIndex < 0 || fromIndex >= nodes.Count || toIndex < 0 || toIndex >= nodes.Count)
            {
                return LinkRejectionReason.NotUpward;
            }

            StarEvalNode fromNode = nodes[fromIndex];
            StarEvalNode toNode = nodes[toIndex];

            if (fromNode.Position.y >= toNode.Position.y - UpwardEpsilon)
            {
                return LinkRejectionReason.NotUpward;
            }

            int maxInputs = GetMaxInputs(toNode.Type);
            if (maxInputs == 0)
            {
                return LinkRejectionReason.SourceCannotReceiveInput;
            }

            if (lineBudget > 0 && existingLinks.Count >= lineBudget)
            {
                return LinkRejectionReason.LineBudgetReached;
            }

            if (maxLinkDistance > 0f &&
                Vector2.Distance(fromNode.Position, toNode.Position) > maxLinkDistance + 0.001f)
            {
                return LinkRejectionReason.TooFar;
            }

            int currentInputs = 0;
            for (int i = 0; i < existingLinks.Count; i++)
            {
                LinkEdge edge = existingLinks[i];
                if (edge.FromIndex == fromIndex && edge.ToIndex == toIndex)
                {
                    return LinkRejectionReason.Duplicate;
                }

                if (edge.ToIndex == toIndex)
                {
                    currentInputs++;
                }
            }

            if (currentInputs >= maxInputs)
            {
                return LinkRejectionReason.TargetInputLimitReached;
            }

            for (int i = 0; i < existingLinks.Count; i++)
            {
                LinkEdge edge = existingLinks[i];
                Vector2 q1 = nodes[edge.FromIndex].Position;
                Vector2 q2 = nodes[edge.ToIndex].Position;
                if (GeometryUtils.SegmentsIntersect(
                    fromNode.Position, toNode.Position, fromIndex, toIndex,
                    q1, q2, edge.FromIndex, edge.ToIndex))
                {
                    return LinkRejectionReason.CrossingExistingLink;
                }
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                if (i == fromIndex || i == toIndex)
                {
                    continue;
                }

                if (GeometryUtils.DoesSegmentPassThroughPoint(
                    nodes[i].Position, fromNode.Position, toNode.Position, IntermediateStarClearance))
                {
                    return LinkRejectionReason.PassesThroughStar;
                }
            }

            return LinkRejectionReason.None;
        }

        /// <summary>
        /// Evaluates every star in ascending Y-order in a single bottom-to-top pass.
        /// Updates a copy of pulsarLatchedStates and returns full evaluation state.
        /// </summary>
        public static NetworkEvalResult Evaluate(
            IReadOnlyList<StarEvalNode> nodes,
            IReadOnlyList<LinkEdge> links,
            bool[] currentPulsarLatched)
        {
            int count = nodes.Count;
            bool[] starLit = new bool[count];
            bool[] nextLatched = new bool[count];
            if (currentPulsarLatched != null)
            {
                int copyLen = Mathf.Min(count, currentPulsarLatched.Length);
                Array.Copy(currentPulsarLatched, nextLatched, copyLen);
            }

            int[] incomingCounts = new int[count];
            List<int>[] incomingByTarget = new List<int>[count];
            for (int i = 0; i < count; i++)
            {
                incomingByTarget[i] = new List<int>(2);
            }

            for (int i = 0; i < links.Count; i++)
            {
                LinkEdge link = links[i];
                if (link.FromIndex >= 0 && link.FromIndex < count &&
                    link.ToIndex >= 0 && link.ToIndex < count)
                {
                    incomingByTarget[link.ToIndex].Add(link.FromIndex);
                    incomingCounts[link.ToIndex]++;
                }
            }

            // Sort indices in ascending order of Y (then X, then Index for determinism).
            int[] evalOrder = new int[count];
            for (int i = 0; i < count; i++)
            {
                evalOrder[i] = i;
            }

            Array.Sort(evalOrder, (a, b) =>
            {
                int cmpY = nodes[a].Position.y.CompareTo(nodes[b].Position.y);
                if (cmpY != 0) return cmpY;
                int cmpX = nodes[a].Position.x.CompareTo(nodes[b].Position.x);
                if (cmpX != 0) return cmpX;
                return a.CompareTo(b);
            });

            bool targetLit = false;

            for (int k = 0; k < count; k++)
            {
                int idx = evalOrder[k];
                StarEvalNode node = nodes[idx];
                List<int> inputs = incomingByTarget[idx];

                int litInputCount = 0;
                for (int j = 0; j < inputs.Count; j++)
                {
                    if (starLit[inputs[j]])
                    {
                        litInputCount++;
                    }
                }

                bool lit;
                switch (node.Type)
                {
                    case StarType.Source:
                        lit = node.StartLit;
                        break;

                    case StarType.Simple:
                        // Lights if at least 1 connected input is lit.
                        lit = inputs.Count > 0 && litInputCount >= 1;
                        break;

                    case StarType.Dual:
                        // Lights only if both inputs are connected and lit (missing inputs count as dark).
                        lit = inputs.Count == 2 && litInputCount == 2;
                        break;

                    case StarType.Contrary:
                        // Lights if connected and exactly 1 input is lit (missing 2nd input counts as dark).
                        lit = inputs.Count > 0 && litInputCount == 1;
                        break;

                    case StarType.Eclipse:
                        // No connected input stays dark; 1 connected dark input lights up.
                        lit = inputs.Count == 1 && !starLit[inputs[0]];
                        break;

                    case StarType.Pulsar:
                        // Once lit, retains lit state until reset/undo even if input goes dark or is removed.
                        if (nextLatched[idx])
                        {
                            lit = true;
                        }
                        else if (inputs.Count == 1 && starLit[inputs[0]])
                        {
                            nextLatched[idx] = true;
                            lit = true;
                        }
                        else
                        {
                            lit = false;
                        }
                        break;

                    case StarType.Target:
                        lit = inputs.Count == 1 && starLit[inputs[0]];
                        if (lit)
                        {
                            targetLit = true;
                        }
                        break;

                    default:
                        lit = false;
                        break;
                }

                starLit[idx] = lit;
            }

            bool[] linkCarryingLight = new bool[links.Count];
            for (int i = 0; i < links.Count; i++)
            {
                int from = links[i].FromIndex;
                linkCarryingLight[i] = from >= 0 && from < count && starLit[from];
            }

            return new NetworkEvalResult(starLit, nextLatched, linkCarryingLight, incomingCounts, targetLit);
        }

        /// <summary>
        /// Converts a link rejection reason into a brief, jargon-free player message.
        /// </summary>
        public static string GetRejectionMessage(LinkRejectionReason reason)
        {
            return reason switch
            {
                LinkRejectionReason.NotUpward => "Light only travels upward",
                LinkRejectionReason.Duplicate => "Stars are already connected",
                LinkRejectionReason.SourceCannotReceiveInput => "Source stars only send light",
                LinkRejectionReason.TargetInputLimitReached => "This star cannot take more links",
                LinkRejectionReason.TooFar => "Too far to reach directly",
                LinkRejectionReason.CrossingExistingLink => "Constellation lines cannot cross",
                LinkRejectionReason.PassesThroughStar => "Line passes through another star",
                LinkRejectionReason.LineBudgetReached => "No lines remaining",
                _ => string.Empty
            };
        }
    }
}
