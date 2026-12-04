using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Entry point for the separate PlayMode gate: Unity must stay open across the domain reload.
[InitializeOnLoad]
public static class Port41Round4PlayRunner
{
	private const string Pending = "Port41.E8.Pending";
	private const string Deadline = "Port41.E8.Deadline";
	private const string Round = "Port41.PlayMode.Round";
	private static IEnumerator routine;
	private static int lastFrame = -1;
	private static string firstError;
	private static IDisposable realSceneProfile;

	static Port41Round4PlayRunner()
	{
		if (SessionState.GetBool(Pending, false))
		{
			if (SessionState.GetInt(Round, 4) >= 20) PrepareRealScene();
			EditorApplication.update += Tick;
		}
	}

	public static void Run() => Start(4);

	public static void RunRound5() => Start(5);

	public static void RunRound6() => Start(6);

	public static void RunRound7() => Start(7);

	public static void RunRound8() => Start(8);

	public static void RunRound10() => Start(10);

	public static void RunRound11() => Start(11);

	public static void RunRound12() => Start(12);

	public static void RunRound13() => Start(13);

	public static void RunRound14() => Start(14);

	public static void RunRound15() => Start(15);

	public static void RunRound16() => Start(16);

	public static void RunRound17() => Start(17);

	public static void RunRound18() => Start(18);

	public static void RunRound19() => Start(19);

	public static void RunRound20() => Start(20);

	public static void RunRound21() => Start(21);

	public static void RunRound22() => Start(22);
	public static void RunRound23() => Start(23);
	public static void RunRound24() => Start(24);
	public static void RunRound25() => Start(25);
	public static void RunRound26() => Start(26);
	public static void RunRound27() => Start(27);
	public static void RunRound28() => Start(28);
	public static void RunRound29() => Start(29);
	public static void RunRound30() => Start(30);
	public static void RunRound31() => Start(31);
	public static void RunRound96() => Start(96);
	public static void RunRound97() => Start(97);
	public static void RunRound98() => Start(98);
	public static void RunRound99() => Start(99);
	public static void RunRound100() => Start(100);
	public static void RunRound101() => Start(101);
	public static void RunRound102() => Start(102);
	public static void RunRound103() => Start(103);
	public static void RunRound104() => Start(104);
	public static void RunRound105() => Start(105);
	public static void RunRound106() => Start(106);

	private static void PrepareRealScene()
	{
		string directory = SessionState.GetString("Port41.E23.Profile", "");
		realSceneProfile ??= EvolutionSaveProfiles.UseTestDirectory(directory);
		Application.logMessageReceived -= Observe;
		Application.logMessageReceived += Observe;
	}

	private static void Start(int round)
	{
		if (!Application.isBatchMode || EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
			throw new InvalidOperationException("Run this gate in batch mode with the iOS build target.");
		if (round >= 20)
		{
			EditorSceneManager.OpenScene(Port41Round20RealTouchTests.ScenePath, OpenSceneMode.Single);
			SessionState.SetString("Port41.E23.Profile", Port41VerificationPaths.Scratch(
				"Port41-E23-" + Guid.NewGuid().ToString("N")));
			PrepareRealScene();
		}
		else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		SessionState.SetInt(Round, round);
		SessionState.SetBool(Pending, true);
		float deadlineSeconds = round == 22 || round >= 24 ? 600f : round >= 18 ? 300f : 90f;
		SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + deadlineSeconds);
		EditorApplication.update -= Tick;
		EditorApplication.update += Tick;
		EditorApplication.EnterPlaymode();
	}

	private static void Observe(string text, string stack, LogType type)
	{
		if (firstError == null && (type == LogType.Exception || type == LogType.Error || type == LogType.Assert))
			firstError = text + "\n" + stack;
	}

	private static void Tick()
	{
		try
		{
			if (EditorApplication.timeSinceStartup >= SessionState.GetFloat(Deadline, 0f))
				throw new TimeoutException("Port41 PlayMode gate did not finish.");
			if (!Application.isPlaying || !EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
			lastFrame = Time.frameCount;
			int round = SessionState.GetInt(Round, 4);
			if (routine == null && round >= 20)
			{
				Port41Round2PrefabTests.ProtectFontCachesDuringBatchValidation();
				routine = round switch
				{
					106 => Port41Round106AllModesParityTests.RunLive(),
					105 => Port41Round105GlobalUxTests.RunLive(),
					104 => Port41Round104BlindSpotTests.RunLive(),
					103 => Port41Round103DeviceBugfixesTests.RunLive(),
					102 => Port42Batch4VerificationTests.RunLive(),
					101 => Port42Batch3VerificationTests.RunLive(),
					100 => Port42Batch2VerificationTests.RunLive(),
					99 => Port42Batch1VerificationTests.RunLive(),
					98 => Port41Round98V42ParityTests.RunLive(),
					97 => Port41Round97AllPlantsAuditTests.RunLive(),
					96 => Port41Round96MaLiangChomperTests.RunLive(),
					31 => Port41Round31Authentic41Tests.RunLive(),
					30 => Port41Round30ParityTests.RunLive(),
					29 => Port41Round29ParityTests.RunLive(),
					28 => Port41Round28ParityTests.RunLive(),
					27 => Port41Round27LiveMenuPlayModeTests.RunLive(),
					26 => Port41Round26FinalPolishTests.RunLive(),
					25 => Port41Round25GrandUnificationTests.RunLive(),
					24 => Port41Round24SurrogatePlayTests.RunLive(),
					23 => Port41Round23FullParityTests.RunLive(),
					22 => Port41Round22ModeTests.RunLive(),
					21 => Port41Round21VisionLetterboxTests.RunLive(),
					_ => Port41Round20RealTouchTests.RunLive()
				};
			}
			if (routine == null)
			{
				Application.logMessageReceived += Observe;
				// The real bullet's out-of-bounds check and its arc use the board camera.
				var cameraObject = new GameObject("Port41 Test Camera", typeof(Camera), typeof(AudioListener));
				cameraObject.tag = "MainCamera";
				cameraObject.transform.position = new Vector3(2f, 0f, -10f);
				var camera = cameraObject.GetComponent<Camera>();
				camera.orthographic = true;
				camera.orthographicSize = 10f;
				typeof(GameAPP).GetMethod("LoadResources", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
				MixData.InitMixData();
				Port41ContentBootstrap.ResetForTests();
				Port41ContentBootstrap.ForceRegisterInEditorOrTests();
				Port41Round2PrefabTests.ProtectFontCachesDuringBatchValidation();
				switch (round)
				{
					case 19:
						routine = Port41Round19Tests.RunLive();
						break;
					case 18:
						routine = Port41Round18Tests.RunLive();
						break;
					case 17:
						routine = Port41Round17Tests.RunLive();
						break;
					case 16:
						routine = Port41Round16Tests.RunLive();
						break;
					case 15:
						routine = Port41Round15Tests.RunLive();
						break;
					case 14:
						routine = Port41Round14Tests.RunLive();
						break;
					case 13:
						routine = Port41Round13Tests.RunLive();
						break;
					case 12:
						routine = Port41Round12Tests.RunLive();
						break;
					case 11:
						routine = Port41Round11Tests.RunLive();
						break;
					case 10:
						routine = Port41Round10Tests.RunLive();
						break;
					case 8:
						routine = Port41Round8Tests.RunLive();
						break;
					case 7:
						routine = Port41Round7Tests.RunLive();
						break;
					case 6:
						routine = Port41Round6Tests.RunLive();
						break;
					case 5:
						routine = Port41Round5Tests.RunLive();
						break;
					default:
						Port41Round4PlacementTests.Run();
						routine = Port41Round4CombatTests.RunLive();
						break;
				}
			}
			if (firstError != null) throw new InvalidOperationException(firstError);
			bool pending = routine.MoveNext();
			if (firstError != null) throw new InvalidOperationException(firstError);
			if (!pending)
			{
				Debug.Log($"[E{(round >= 10 ? round + 3 : round + 4)} LIVE PASS] Round {round} PlayMode checks passed.");
				Finish(0);
			}
		}
		catch (Exception ex)
		{
			Debug.LogException(ex);
			Finish(1);
		}
	}

	private static void Finish(int code)
	{
		EditorApplication.update -= Tick;
		Application.logMessageReceived -= Observe;
		SessionState.EraseBool(Pending);
		SessionState.EraseInt(Round);
		SessionState.EraseFloat(Deadline);
		SessionState.EraseString("Port41.E23.Profile");
		try { (routine as IDisposable)?.Dispose(); }
		catch (Exception ex) { Debug.LogException(ex); code = 1; }
		// Application.quitting still writes game state after the checks finish.
		EditorApplication.Exit(code);
	}

	internal static IEnumerator RunSuites(int round, params (string name, IEnumerator steps)[] suites)
	{
		var failures = new List<Exception>();
		foreach (var (name, steps) in suites)
		{
			try
			{
				while (AdvanceSuite(round, name, steps, failures))
					yield return steps.Current;
			}
			finally
			{
				(steps as IDisposable)?.Dispose();
			}
		}
		if (failures.Count > 0)
			throw new AggregateException($"Round {round} PlayMode failures.", failures);
	}

	private static bool AdvanceSuite(int round, string name, IEnumerator steps, List<Exception> failures)
	{
		try
		{
			return steps.MoveNext();
		}
		catch (Exception error)
		{
			Debug.LogWarning($"E{(round >= 10 ? round + 3 : round + 4)} {name} failed: {error}");
			failures.Add(new InvalidOperationException(name, error));
			return false;
		}
	}
}
