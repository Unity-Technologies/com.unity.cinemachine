using System.Linq;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.Splines;

namespace Unity.Cinemachine.Tests
{
    [TestFixture]
    public class SplineSmootherTests : CinemachineFixtureBase
    {
        static readonly float3[] k_Positions =
        {
            new(0, 0, 0), new(4, 1, 2), new(9, -1, 3), new(12, 2, 8), new(15, 0, 10),
        };

        // UUM-162834
        [TestCase(3)]
        [TestCase(5)]
        public void SmoothedOpenSplineCurvesMatchSmoothControlPoints(int knotCount)
        {
            var knots = k_Positions.Take(knotCount).ToArray();
            var go = CreateGameObject("Spline", typeof(SplineContainer));
            var container = go.GetComponent<SplineContainer>();
            container.Spline = SplineFactory.CreateLinear(knots, false);
            var smoother = (CinemachineSplineSmoother)AddComponent(go, typeof(CinemachineSplineSmoother));

            smoother.SmoothSplineNow();

            var p1 = new float3[knotCount];
            var p2 = new float3[knotCount];
            SplineHelpers.ComputeSmoothControlPoints(ref knots, ref p1, ref p2);

            for (int i = 0; i < knotCount - 1; ++i)
            {
                var curve = container.Spline.GetCurve(i);
                Assert.That(math.distance(curve.P1, p1[i]), Is.LessThan(1e-3f), $"P1 of curve {i}");
                Assert.That(math.distance(curve.P2, p2[i]), Is.LessThan(1e-3f), $"P2 of curve {i}");
            }
        }
    }
}
