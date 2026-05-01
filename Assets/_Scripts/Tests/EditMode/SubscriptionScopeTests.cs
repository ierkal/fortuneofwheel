using System;
using NUnit.Framework;
using Game.Domain.Events;

namespace Game.Tests.EditMode
{
    public class SubscriptionScopeTests
    {
        private readonly struct TestEvent
        {
            public int Value { get; }
            public TestEvent(int v) => Value = v;
        }

        [Test]
        public void Subscribe_ThroughScope_HandlerInvoked()
        {
            EventBus bus = new EventBus();
            SubscriptionScope scope = new SubscriptionScope(bus);
            int received = 0;
            scope.Subscribe<TestEvent>(e => received = e.Value);

            bus.Publish(new TestEvent(42));

            Assert.AreEqual(42, received);
            scope.Dispose();
        }

        [Test]
        public void Dispose_RemovesSingleSubscription()
        {
            EventBus bus = new EventBus();
            SubscriptionScope scope = new SubscriptionScope(bus);
            int count = 0;
            scope.Subscribe<TestEvent>(_ => count++);

            scope.Dispose();
            bus.Publish(new TestEvent(1));

            Assert.AreEqual(0, count);
        }

        [Test]
        public void Dispose_RemovesMultipleSubscriptions()
        {
            EventBus bus = new EventBus();
            SubscriptionScope scope = new SubscriptionScope(bus);
            int count = 0;
            scope.Subscribe<TestEvent>(_ => count++);
            scope.Subscribe<TestEvent>(_ => count++);
            scope.Subscribe<TestEvent>(_ => count++);

            scope.Dispose();
            bus.Publish(new TestEvent(1));

            Assert.AreEqual(0, count);
        }

        [Test]
        public void Dispose_TwiceIsSafe()
        {
            EventBus bus = new EventBus();
            SubscriptionScope scope = new SubscriptionScope(bus);
            scope.Subscribe<TestEvent>(_ => { });

            scope.Dispose();
            Assert.DoesNotThrow(() => scope.Dispose());
        }

        [Test]
        public void Constructor_WithNullBus_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new SubscriptionScope(null));
        }

        [Test]
        public void Subscribe_WithNullHandler_ThrowsArgumentNullException()
        {
            EventBus bus = new EventBus();
            SubscriptionScope scope = new SubscriptionScope(bus);
            Assert.Throws<ArgumentNullException>(() => scope.Subscribe<TestEvent>(null));
            scope.Dispose();
        }

        [Test]
        public void DisposingOneScope_DoesNotAffectAnotherScope()
        {
            EventBus bus = new EventBus();
            SubscriptionScope scopeA = new SubscriptionScope(bus);
            SubscriptionScope scopeB = new SubscriptionScope(bus);
            int countA = 0, countB = 0;
            scopeA.Subscribe<TestEvent>(_ => countA++);
            scopeB.Subscribe<TestEvent>(_ => countB++);

            scopeA.Dispose();
            bus.Publish(new TestEvent(1));

            Assert.AreEqual(0, countA, "scopeA disposed; should not fire.");
            Assert.AreEqual(1, countB, "scopeB intact; should still fire.");
            scopeB.Dispose();
        }
    }
}