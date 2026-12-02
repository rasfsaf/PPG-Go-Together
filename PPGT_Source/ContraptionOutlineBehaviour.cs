using System;
using PPGT.LobbySystem;
using UnityEngine;

namespace PPGT
{
	internal class ContraptionOutlineBehaviour : MonoBehaviour
	{
		private void Update()
		{
			base.transform.position = Vector2.Lerp(base.transform.position, MousePositionSync.GetWorldPosition(this.m_PlayerId), Time.unscaledDeltaTime * 25f);
		}

		internal void Initialize(uint playerId, ContraptionOutline outline, bool flipped)
		{
			base.transform.position = MousePositionSync.GetWorldPosition(playerId);
			this.m_PlayerId = playerId;
			base.transform.localScale = new Vector3(flipped ? (-1f) : 1f, 1f, 1f);
			if (outline == null || outline.Rectangles == null || outline.Rectangles.Length == 0)
			{
				return;
			}
			int count = outline.Rectangles.Length;
			int step = count > 400 ? Mathf.CeilToInt(count / 400f) : 1;
			for (int i = 0; i < count; i += step)
			{
				RotatedRectangle rotatedRectangle = outline.Rectangles[i];
				GameObject gameObject = UnityEngine.Object.Instantiate<GameObject>(SpawnableOutlineBehaviour.Instance.RectPrefab, base.transform);
				SpriteRenderer component = gameObject.GetComponent<SpriteRenderer>();
				component.color = LobbyManager.GetColor(playerId);
				gameObject.transform.localPosition = rotatedRectangle.Center;
				gameObject.transform.localEulerAngles = new Vector3(0f, 0f, rotatedRectangle.AngleDegrees);
				component.size = rotatedRectangle.Size;
			}
		}

		private uint m_PlayerId;
	}
}
