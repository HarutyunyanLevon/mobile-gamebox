using Gamebox.Tiles.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Tiles
{
    // The letter of the day: what it pays, and whether it is open, waits or is delivered.
    public class LetterWindow : UI.Window
    {
        [SerializeField] TMP_Text _text, _pays, _gift, _playText;
        [SerializeField] GameObject _reward;
        [SerializeField] Button _play;

        public bool Plays { get; private set; }

        public void Setup(TilesCareer career, TilesConfig config, TilesWordsAsset words, bool noLives)
        {
            var state = career.Letter;
            bool open = state is LetterState.New or LetterState.Waiting;
            _text.text = noLives ? words.LetterNoLives : state == LetterState.Delivered ? words.LetterDelivered : state == LetterState.Waiting ? words.LetterWaiting : words.LetterNew;
            _reward.SetActive(open);
            _pays.SetText(words.LetterPays, config.LetterCoins);
            int left = config.LetterGiftEvery - career.LettersWon % config.LetterGiftEvery;
            if (open && left == 1) _gift.text = words.LetterGiftNow;
            else _gift.SetText(words.LetterGift, left);
            _playText.text = !open ? words.LetterClose : state == LetterState.Waiting ? words.LetterGoOn : words.LetterOpen;
            _play.onClick.AddListener(() => { Plays = open; Close(); });
        }
    }
}
