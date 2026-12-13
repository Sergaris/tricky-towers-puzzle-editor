using System;
using System.Collections.Generic;
using TrickyTowersPuzzleEditor.Installer;
using Xunit;

namespace TrickyTowersPuzzleEditor.Installer.Tests
{
    public class PayloadLogicTests
    {
        [Fact]
        public void HashEquals_is_case_insensitive()
        {
            Assert.True(PayloadLogic.HashEquals("AbCd", "abcd"));
            Assert.False(PayloadLogic.HashEquals("a", "b"));
            Assert.False(PayloadLogic.HashEquals(null, "a"));
        }

        [Fact]
        public void PickFirstMatching_prefers_first_good_candidate()
        {
            var list = new List<(string label, string sha)>
            {
                ("embedded", "bad"),
                ("local", "GOOD"),
                ("download", "GOOD"),
            };
            string pick = PayloadLogic.PickFirstMatching("good", list, out string[] rejected);
            Assert.Equal("local", pick);
            Assert.Equal(new[] { "embedded" }, rejected);
        }

        [Fact]
        public void PickFirstMatching_returns_null_when_none_match()
        {
            var list = new List<(string label, string sha)> { ("a", "1"), ("b", "2") };
            string pick = PayloadLogic.PickFirstMatching("x", list, out string[] rejected);
            Assert.Null(pick);
            Assert.Equal(2, rejected.Length);
        }
    }
}
