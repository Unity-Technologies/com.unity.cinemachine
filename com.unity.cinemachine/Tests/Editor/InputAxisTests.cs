using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;

namespace Unity.Cinemachine.Tests.Editor
{
    [TestFixture]
    public class InputAxisTests
    {
        const float k_DeltaTime = 0.1f;
        [SetUp] public void Setup() { CinemachineCore.CurrentUnscaledTimeTimeOverride = 0f; }
        [TearDown] public void TearDown() { CinemachineCore.CurrentUnscaledTimeTimeOverride = -1; }

        static IEnumerable AxisDriverAccelTestCases
        {
            get
            {
                yield return new TestCaseData(0);
                yield return new TestCaseData(0.1f);
                yield return new TestCaseData(0.2f);
                yield return new TestCaseData(0.3f);
                yield return new TestCaseData(0.4f);
                yield return new TestCaseData(0.5f);
            }
        }

        [Test, TestCaseSource(nameof(AxisDriverAccelTestCases))]
        public void TestAxisDriverAccel(float accelTime)
        {
            var axis = new InputAxis { Range = new Vector2(-100f, 100f), Value = 0, Center = 0, Wrap = false };
            var driver = new DefaultInputAxisDriver{ AccelTime = accelTime, DecelTime = accelTime };
            axis.Validate();
            driver.Validate();
            var prevValue = axis.Value;
            var prevDelta = 0f;
            var inputValue = 1;

            // Accelerate to speed
            for (int i = 0; i < 20; ++i)
            {
                driver.ProcessInput(ref axis, inputValue, k_DeltaTime);
                var delta = axis.Value - prevValue;
                UnityEngine.Assertions.Assert.IsTrue(delta > prevDelta); // must be speeding up
                prevValue = axis.Value;
                prevDelta = delta;
                if (k_DeltaTime * i >= accelTime)
                    break;
                UnityEngine.Assertions.Assert.IsTrue(delta < inputValue * k_DeltaTime); // must be not at target speed
            }
            // Must have reached the target speed
            UnityEngine.Assertions.Assert.AreApproximatelyEqual(prevDelta, inputValue * k_DeltaTime, 0.001f);

            // Decelerate to zero
            inputValue = 0;
            for (int i = 0; i < 20; ++i)
            {
                driver.ProcessInput(ref axis, inputValue, k_DeltaTime);
                var delta = axis.Value - prevValue;
                UnityEngine.Assertions.Assert.IsTrue(delta < prevDelta); // must be slowing down
                prevValue = axis.Value;
                prevDelta = delta;
                if (k_DeltaTime * i >= accelTime)
                    break;
                UnityEngine.Assertions.Assert.IsTrue(delta > 0); // must be not at target speed
            }
            // Must have reached zero speed
            UnityEngine.Assertions.Assert.AreApproximatelyEqual(prevDelta, 0, 0.001f);
        }

        static IEnumerable AxisStateTestCases
        {
            get
            {
                yield return new TestCaseData(new Vector2(-100f, 100f), false, 0.5f, 0.5f, 0.1f,
                    new[]{0.006018929f, 0.01443404f, 0.02380308f});
                yield return new TestCaseData(new Vector2(-100f, 100f), false, 0.5f, 0.5f, 0.5f,
                    new[]{0.03009464f, 0.07217018f, 0.1190154f});
                yield return new TestCaseData(new Vector2(-100f, 100f), false, 0.5f, 0.5f, 1.0f,
                    new[]{0.06018928f, 0.1443404f, 0.2380308f});
                yield return new TestCaseData(new Vector2(-100f, 100f), false, 0.5f, 0.5f, 100.0f,
                    new[]{6.018928f, 14.43403f, 23.80308f});
            }
        }

        [Test, TestCaseSource(nameof(AxisStateTestCases))]
        public void TestInputAxis(
            Vector2 range, bool wrap, float accelTime, float decelTime, float inputValue, float[] expectedResults)
        {
            var axis = new InputAxis { Range = range, Center = 0, Wrap = wrap };
            axis.Validate();
            var driver = new DefaultInputAxisDriver { AccelTime = accelTime, DecelTime = decelTime };
            driver.Validate();
            foreach (var result in expectedResults)
            {
                driver.ProcessInput(ref axis, inputValue, k_DeltaTime);
                UnityEngine.Assertions.Assert.AreApproximatelyEqual(axis.Value, result);
            }
        }

        static IEnumerable RecenteringTestCases
        {
            get
            {
                yield return new TestCaseData(50, 0, 0);
                yield return new TestCaseData(50, 0, 1);
                yield return new TestCaseData(50, 10, 5);
                yield return new TestCaseData(50, -10, 5);
                yield return new TestCaseData(50, 80, 5);
            }
        }

        [Test, TestCaseSource(nameof(RecenteringTestCases))]
        public void TestInputAxisRecentering(float value, float center, float recenterTime)
        {
            var axis = new InputAxis
            {
                Range = new Vector2(-100, 100),
                Value = value,
                Center = center
            };
            axis.Recentering.Time = recenterTime;
            axis.Validate();

            // Should not recenter
            axis.Recentering.Enabled = false;
            axis.UpdateRecentering(k_DeltaTime, false);
            UnityEngine.Assertions.Assert.AreApproximatelyEqual(axis.Value, value);

            // Should not recenter
            axis.Recentering.Enabled = true;
            axis.UpdateRecentering(k_DeltaTime, true); // cancel recentering
            UnityEngine.Assertions.Assert.AreApproximatelyEqual(axis.Value, value);

            // Recenter now
            var distance = Mathf.Abs(axis.Value - axis.Center);
            for (float t = 0; t < axis.Recentering.Time; t += k_DeltaTime)
            {
                axis.UpdateRecentering(k_DeltaTime, false);
                var d = Mathf.Abs(axis.Value - axis.Center);
                UnityEngine.Assertions.Assert.IsTrue(d < distance);
                distance = d;
                if (d < 0.001f)
                    break;
            }
            // We can't test that it gets there because SmoothDamp is not so precise
        }

        [Test]
        public void MomentaryAxisUsesAccelTimeWhenPressedAndDecelTimeWhenReleased()
        {
            const float inputValue = 10;
            var axis = new InputAxis
            {
                Range = new Vector2(-100f, 100f), Value = 0, Center = 0,
                Restrictions = InputAxis.RestrictionFlags.Momentary
            };

            var driver = new DefaultInputAxisDriver { AccelTime = 0.1f, DecelTime = 1f };
            for (int i = 0; i < 10; ++i)
                driver.ProcessInput(ref axis, inputValue, k_DeltaTime);
            Assert.AreEqual(inputValue, axis.Value, 0.01f);
            driver.ProcessInput(ref axis, 0, k_DeltaTime);
            Assert.Greater(axis.Value, inputValue * 0.5f, "Release must use DecelTime");

            axis.Value = axis.Center;
            driver = new DefaultInputAxisDriver { AccelTime = 1f, DecelTime = 0.1f };
            driver.ProcessInput(ref axis, inputValue, k_DeltaTime);
            Assert.Less(axis.Value, inputValue * 0.5f, "Press must use AccelTime");
            for (int i = 0; i < 30; ++i)
                driver.ProcessInput(ref axis, inputValue, k_DeltaTime);
            Assert.AreEqual(inputValue, axis.Value, 0.01f);
            driver.ProcessInput(ref axis, 0, k_DeltaTime);
            Assert.Less(axis.Value, inputValue * 0.1f, "Release must use DecelTime");
        }

        static IEnumerable MomentaryAxisReleaseTestCases
        {
            get
            {
                yield return new TestCaseData(0f, 10f, 0f).SetName("Release_Positive");
                yield return new TestCaseData(0f, -10f, 0f).SetName("Release_Negative");
                yield return new TestCaseData(30f, 10f, 0f).SetName("Release_NonZeroCenter");
                yield return new TestCaseData(0f, 10f, 5f).SetName("PartialRelease");
                yield return new TestCaseData(0f, 10f, -10f).SetName("Reversal");
                yield return new TestCaseData(30f, -10f, 10f).SetName("Reversal_NonZeroCenter");
            }
        }

        [Test, TestCaseSource(nameof(MomentaryAxisReleaseTestCases))]
        public void MomentaryAxisUsesDecelTimeWhenMovingTowardCenter(float center, float heldInput, float newInput)
        {
            var axis = new InputAxis
            {
                Range = new Vector2(-100f, 100f), Value = center, Center = center,
                Restrictions = InputAxis.RestrictionFlags.Momentary
            };
            var driver = new DefaultInputAxisDriver { AccelTime = 0.1f, DecelTime = 1f };
            for (int i = 0; i < 10; ++i)
                driver.ProcessInput(ref axis, heldInput, k_DeltaTime);
            Assert.AreEqual(center + heldInput, axis.Value, 0.01f);

            driver.ProcessInput(ref axis, newInput, k_DeltaTime);
            var remaining = (axis.Value - (center + newInput)) / (heldInput - newInput);
            Assert.Greater(remaining, 0.5f, "Moving toward center must use DecelTime");
        }

        [TestCase(0f, 10f)]
        [TestCase(30f, -10f)]
        public void MomentaryAxisUsesAccelTimePastCenterWhenReversingWithZeroDecelTime(float center, float heldInput)
        {
            var axis = new InputAxis
            {
                Range = new Vector2(-100f, 100f), Value = center + heldInput, Center = center,
                Restrictions = InputAxis.RestrictionFlags.Momentary
            };
            var driver = new DefaultInputAxisDriver { AccelTime = 1f, DecelTime = 0f };

            driver.ProcessInput(ref axis, -heldInput, k_DeltaTime);
            var progressPastCenter = (center - axis.Value) / heldInput;
            Assert.Greater(progressPastCenter, 0f, "Zero DecelTime must reach center at once");
            Assert.Less(progressPastCenter, 0.5f, "Moving away from center must use AccelTime");
        }
    }
}
