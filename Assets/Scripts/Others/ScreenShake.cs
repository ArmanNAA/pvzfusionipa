using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public class ScreenShake : MonoBehaviour
{
	private const float ShakeMagnitude = 0.1f;

	private static float shakeDuration;
	private Camera view;
	private Vector3 frameOffset;
	private Vector3 positionBeforeRender;
	private Vector3 shakenPosition;
	private bool offsetApplied;

	private void OnEnable()
	{
		view = GetComponent<Camera>();
		RenderPipelineManager.beginCameraRendering += BeginCameraRendering;
		RenderPipelineManager.endCameraRendering += EndCameraRendering;
	}

	private void OnDisable()
	{
		RenderPipelineManager.beginCameraRendering -= BeginCameraRendering;
		RenderPipelineManager.endCameraRendering -= EndCameraRendering;
		RestoreRenderPose();
	}

	public void Update()
	{
		frameOffset = Vector3.zero;
		if (!CheckShake())
		{
			shakeDuration = 0f;
			return;
		}
		if (shakeDuration <= 0f) return;
		shakeDuration = Mathf.Max(0f, shakeDuration - Time.unscaledDeltaTime);
		frameOffset = Random.insideUnitCircle * ShakeMagnitude;
	}

	private static bool CheckShake()
	{
		if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame
			|| GameAPP.config?.disableScreenShake == true) return false;

		Board board = Board.Instance;
		return board == null || (!board.boardTag.rogueShooting && !board.boardTag.freeCamera
			&& !board.boardTag.isMidMap);
	}

	private void BeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
	{
		if (renderingCamera == view) ApplyRenderOffset();
	}

	private void EndCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
	{
		if (renderingCamera == view) RestoreRenderPose();
	}

	private void ApplyRenderOffset()
	{
		RestoreRenderPose();
		if (frameOffset == Vector3.zero || !CheckShake()
			|| (Mouse.Instance != null && Mouse.Instance.ViewportGestureBusy)
			|| (view.TryGetComponent<BoardViewportController>(out var viewport) && viewport.IsPanDragging)) return;

		// Render from an offset only after the viewport and input systems have
		// finished using the camera's real world pose.
		positionBeforeRender = transform.localPosition;
		shakenPosition = positionBeforeRender + frameOffset;
		transform.localPosition = shakenPosition;
		offsetApplied = true;
	}

	private void RestoreRenderPose()
	{
		if (!offsetApplied) return;
		offsetApplied = false;
		if (transform.localPosition.Equals(shakenPosition))
			transform.localPosition = positionBeforeRender;
	}

	public static void TriggerShake(float duration = 0.15f)
	{
		if (CheckShake()) shakeDuration = duration;
	}
}
