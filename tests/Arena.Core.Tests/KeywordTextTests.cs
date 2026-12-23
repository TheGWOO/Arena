using Arena.Core.Content;

namespace Arena.Core.Tests;

public class KeywordTextTests
{
	[Fact]
	public void A_keyword_reads_with_its_own_words_or_others()
	{
		const string text = "+2 Mult aux coups de {dos}, {poussee|repousse} de 1, {gold:+1 Mult}.";
		Assert.Empty(KeywordText.Problems(text));
		var marks = KeywordText.Marks(text).ToList();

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
	public void Plain_text_keeps_the_words()
	{
		Assert.Equal("+1 Mult, repousse de dos.", KeywordText.Plain("{gold:+1 Mult}, {poussee|repousse} de {dos}."));
	}
}
