using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>Feld im Mutationsalbum (D248): Sammelbild mit Parteikommentar oder schwarzer Umriss mit Hinweis.</summary>
    public class AlbumTile : MonoBehaviour
    {
        [SerializeField] Image paper, picture;
        [SerializeField] TMP_Text title, line, stamp;
        [SerializeField] Color paperFound = new Color(0.95f, 0.91f, 0.8f), paperMissing = new Color(0.72f, 0.68f, 0.58f), missing = new Color(0.09f, 0.07f, 0.06f, 0.92f);

        public void Setup(Image paperImg, Image pictureImg, TMP_Text titleText, TMP_Text lineText, TMP_Text stampText)
        {
            paper = paperImg;
            picture = pictureImg;
            title = titleText;
            line = lineText;
            stamp = stampText;
        }

        public void Fill(Sprite sprite, bool found, bool isNew, string name, string text, string stampText)
        {
            picture.sprite = sprite;
            picture.color = found ? Color.white : missing;
            paper.color = found ? paperFound : paperMissing;
            title.text = name;
            line.text = text;
            stamp.text = stampText;
            stamp.gameObject.SetActive(isNew);
        }
    }
}
