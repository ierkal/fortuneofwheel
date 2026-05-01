using System;
using NUnit.Framework;
using Game.Domain.Events;

namespace Game.Tests.EditMode
{
    public class EventBusTests
    {
        // Test event types
        private readonly struct TestEventA
        {
            public int Value { get; }
            public TestEventA(int value) => Value = value;
        }

        private readonly struct TestEventB
        {
            public string Text { get; }
            public TestEventB(string text) => Text = text;
        }

        [Test]
        public void Subscribe_ThenPublish_HandlerInvokedWithPayload()
        {
            EventBus bus = new EventBus();
            int receivedValue = 0;
            bus.Subscribe<TestEventA>(e => receivedValue = e.Value);

            bus.Publish(new TestEventA(42));

            Assert.AreEqual(42, receivedValue);
        }

        [Test]
        public void Publish_WithMultipleSubscribers_AllInvoked()
        {
            EventBus bus = new EventBus();
            int countA = 0, countB = 0;
            bus.Subscribe<TestEventA>(_ => countA++);
            bus.Subscribe<TestEventA>(_ => countB++);

            bus.Publish(new TestEventA(1));

            Assert.AreEqual(1, countA);
            Assert.AreEqual(1, countB);
        }

        [Test]
        public void Unsubscribe_HandlerNoLongerInvoked()
        {
            EventBus bus = new EventBus();
            int count = 0;
            Action<TestEventA> handler = _ => count++;
            bus.Subscribe(handler);

            bus.Publish(new TestEventA(1));
            bus.Unsubscribe(handler);
            bus.Publish(new TestEventA(2));

            Assert.AreEqual(1, count, "Handler invoked after unsubscribe.");
        }

        [Test]
        public void Publish_WithNoSubscribers_DoesNotThrow()
        {
            EventBus bus = new EventBus();
            Assert.DoesNotThrow(() => bus.Publish(new TestEventA(1)));
        }

        [Test]
        public void Publish_DifferentEventTypes_DoNotCrossTalk()
        {
            EventBus bus = new EventBus();
            int aCount = 0, bCount = 0;
            bus.Subscribe<TestEventA>(_ => aCount++);
            bus.Subscribe<TestEventB>(_ => bCount++);

            bus.Publish(new TestEventA(1));

            Assert.AreEqual(1, aCount);
            Assert.AreEqual(0, bCount, "TestEventA published; TestEventB handler should not fire.");
        }

        [Test]
        public void Subscribe_WithNullHandler_ThrowsArgumentNullException()
        {
            EventBus bus = new EventBus();
            Assert.Throws<ArgumentNullException>(() => bus.Subscribe<TestEventA>(null));
        }

        [Test]
        public void Unsubscribe_WithNullHandler_ThrowsArgumentNullException()
        {
            EventBus bus = new EventBus();
            Assert.Throws<ArgumentNullException>(() => bus.Unsubscribe<TestEventA>(null));
        }

        [Test]
        public void Unsubscribe_HandlerNeverSubscribed_DoesNotThrow()
        {
            EventBus bus = new EventBus();
            Action<TestEventA> handler = _ => { };
            Assert.DoesNotThrow(() => bus.Unsubscribe(handler));
        }

        [Test]
        public void Unsubscribe_LastHandler_AllowsCleanResubscribe()
        {
            EventBus bus = new EventBus();
            Action<TestEventA> handler = _ => { };
            bus.Subscribe(handler);
            bus.Unsubscribe(handler);

            // Re-subscribe and publish — proves no stale state.
            int count = 0;
            bus.Subscribe<TestEventA>(_ => count++);
            bus.Publish(new TestEventA(1));
            Assert.AreEqual(1, count);
        }

        [Test]
        public void Subscribe_SameHandlerTwice_FiresTwice()
        {
            EventBus bus = new EventBus();
            int count = 0;
            Action<TestEventA> handler = _ => count++;
            bus.Subscribe(handler);
            bus.Subscribe(handler);

            bus.Publish(new TestEventA(1));

            Assert.AreEqual(2, count);
        }
    }
}