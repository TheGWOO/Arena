using Arena.Core.Content;

namespace Arena.Core.Tests;

public class KeywordTextTests
{
	[Fact]
	public void Shipped_texts_name_only_known_keywords()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());

		Assert.Empty(KeywordText.Check(content));
	}

	[Fact]
	public void Shipped_relic_texts_mark_their_keywords()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());

		Assert.Contains(content.Relics.Values, r => KeywordText.Marks(r.Text).Any());
	}

	[Fact]
	public void A_keyword_reads_with_its_own_words_or_others()
	{
		var marks = KeywordText.Marks("+2 Mult aux coups de {dos}, {poussee|repousse} de 1, {gold:+1 Mult}.").ToList();

		Assert.Equal([new("dos", "dos"), new("poussee", "repousse")], marks);
	}

	[Theory]
	[InlineData("Frappe de {derriere}.")]
	[InlineData("Frappe de {dos.")]
	[InlineData("Frappe de dos}.")]
	[InlineData("{purple:+1 Mult} de dos.")]
	public void An_unknown_keyword_or_a_stray_brace_is_a_problem(string text)
	{
		Assert.NotEmpty(KeywordText.Problems(text));
	}

	[Fact]
	public void Colour_tags_are_not_keywords()
	{
		Assert.Empty(KeywordText.Problems("{gold:+1 Mult} puis {dos|de dos}."));
	}

	[Fact]
	public void Plain_text_keeps_the_words()
	{
		Assert.Equal("+1 Mult, repousse de dos.", KeywordText.Plain("{gold:+1 Mult}, {poussee|repousse} de {dos}."));
	}
}
