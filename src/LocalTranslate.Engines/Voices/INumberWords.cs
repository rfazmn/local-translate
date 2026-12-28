namespace LocalTranslate.Engines.Voices;

internal interface INumberWords
{
    string Cardinal(string digits);

    string Ordinal(string digits);

    string Year(string digits);
}
