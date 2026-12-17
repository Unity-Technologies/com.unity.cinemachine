using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Splines;
using Unity.Mathematics;

namespace Unity.Cinemachine.Tests
{
    [TestFixture]
    public class CinemachineSplineCartTest : CinemachineRuntimeFixtureBase
    {
        CinemachineSplineCart m_CmSplineCart;
        SplineContainer m_SplineContainer;

        [SetUp]
        public override void SetUp()
        {
            base.SetUp();

            m_SplineContainer = CreateGameObject("Dolly Track", typeof(SplineContainer)).GetComponent<SplineContainer>();
            m_SplineContainer.Spline = SplineFactory.CreateLinear(
                new List<float3> { new(7, 1, -6), new(13, 1, -6), new(13, 1, 1), new(7, 1, 1) }, true);
            m_CmSplineCart = CreateGameObject("CM cart", typeof(CinemachineSplineCart)).GetComponent<CinemachineSplineCart>();
            m_CmSplineCart.Spline = m_SplineContainer;
        }

        [TearDown]
        public override void TearDown()
        {
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator CartPositionIsCorrect()
        {
            m_CmSplineCart.PositionUnits = PathIndexUnit.Distance;
            m_CmSplineCart.SplinePosition = 0;
            yield return null;
            UnityEngine.Assertions.Assert.AreApproximatelyEqual(
                Vector3.Distance(m_CmSplineCart.transform.position, new Vector3(7, 1, -6)), 0, 0.1f);

            m_CmSplineCart.PositionUnits = PathIndexUnit.Normalized;
            m_CmSplineCart.SplinePosition = 1;
            yield return null;
            UnityEngine.Assertions.Assert.AreApproximatelyEqual(
                Vector3.Distance(m_CmSplineCart.transform.position, new Vector3(7, 1, -6)), 0, 0.1f);
        }

        [UnityTest]
        public IEnumerator ScaledSplineDistanceUnitsUseScaledLength()
        {
            // Scaled knots: (14,2,-12), (26,2,-12), (26,2,2), (14,2,2)
            m_SplineContainer.transform.localScale = new Vector3(2, 2, 2);
            m_CmSplineCart.PositionUnits = PathIndexUnit.Distance;
            var corner = new Vector3(26, 2, -12);

            m_CmSplineCart.SplinePosition = 12;
            yield return null;
            Assert.That(Vector3.Distance(m_CmSplineCart.transform.position, corner), Is.LessThan(0.1f));

            var target = CreateGameObject("Target").transform;
            target.position = corner;
            m_CmSplineCart.SplinePosition = 0;
            m_CmSplineCart.TrackingTarget = target;
            m_CmSplineCart.AutomaticDolly.Method = new SplineAutoDolly.NearestPointToTarget();
            m_CmSplineCart.AutomaticDolly.Enabled = true;
            yield return null;
            Assert.That(m_CmSplineCart.SplinePosition, Is.EqualTo(12).Within(0.1f));
            Assert.That(Vector3.Distance(m_CmSplineCart.transform.position, corner), Is.LessThan(0.1f));
        }

        [Test]
        public void NearestPointToTargetUsesSuppliedSplineWhenSenderReferencesAnother()
        {
            m_SplineContainer.transform.localScale = new Vector3(2, 2, 2);
            var other = CreateGameObject("Other Track", typeof(SplineContainer)).GetComponent<SplineContainer>();
            other.Spline = SplineFactory.CreateLinear(
                new List<float3> { new(7, 1, -6), new(13, 1, -6), new(13, 1, 1), new(7, 1, 1) }, true);
            var target = CreateGameObject("Target").transform;
            target.position = new Vector3(13, 1, -6);

            var method = new SplineAutoDolly.NearestPointToTarget();
            var pos = ((SplineAutoDolly.ISplineAutoDolly)method).GetSplinePosition(
                m_CmSplineCart, target, other, 0, PathIndexUnit.Distance, -1);

            // Distance along the unscaled supplied spline, not the cart's scaled one (12)
            Assert.That(pos, Is.EqualTo(6).Within(0.1f));
        }
    }
}
