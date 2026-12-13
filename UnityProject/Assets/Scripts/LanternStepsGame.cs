using UnityEngine;
using Beat = FirstLightBeat;
using Spot = FirstLightQuay.Spot;

public sealed partial class DefenseGame
{
    LanternDialogue dialogue;
    LanternOptics lanternOptics;
    LanternResidents residents;
    LanternCargo returnCargo;
    bool returnOffer,
        conversationCamera,
        speakingToOran,
        introducedPanel,
        localView;
    Vector3 localPortrait;
    float panelMiss,
        storyFeedbackSeconds;
    string storyFeedback;
    bool CanVisitLantern => Passage?.beat == Beat.Complete && !Passage.Returning;
    bool ReturnBack => GameKeyDown(KeyCode.B) || PadDown(PilotInput.Button.L1);
    string ReturnTitle => Passage.PublicBand ? "Nine Minutes of Light" : "The Last Ferry";
    string ReturnPlace =>
        Passage.returnPhase switch
        {
            1 => Passage.PublicBand ? "Lantern Steps" : "The old pier",
            2 => Passage.PublicBand ? "Relief clinic" : "Lantern Steps",
            _ => "Daybreak Quay",
        };

    void Speak(string cue, bool face = false, bool clerk = false)
    {
        dialogue ??= new LanternDialogue();
        Vector3 point = cam.transform.position;
        if (clerk && residents != null)
            point = residents.ClerkEyes;
        else if (dawnport?.Civic.StewardSeen == true)
            point = dawnport.Civic.StewardEyes;
        dialogue.Start(cue, preferences.effects, point);
        localView = false;
        conversationCamera = face;
        speakingToOran = clerk;
        firstRadioSeconds = storyFeedbackSeconds = 0;
    }

    void UpdateVoice(float dt)
    {
        dialogue?.Tick(dt, preferences.effects);
        storyFeedbackSeconds = Mathf.Max(0, storyFeedbackSeconds - dt);
        var civic = dawnport?.Civic;
        if (civic == null)
            return;
        bool speaking = dialogue?.Senn == true;
        civic.SennVoice = speaking ? dialogue.Voice : 0;
        civic.SennSpeakingTime = speaking && Passage.Returning ? dialogue.Clock : -1;
    }

    void DisposeLanternWard()
    {
        lanternOptics?.Dispose();
        lanternOptics = null;
        residents?.Dispose();
        residents = null;
        returnCargo?.Dispose();
        returnCargo = null;
    }

    void StopLanternVisit()
    {
        DisposeLanternWard();
        dialogue?.Dispose();
        dialogue = null;
        conversationCamera = returnOffer = introducedPanel = localView = false;
        storyFeedbackSeconds = panelMiss = 0;
    }

    void AttachLanternWard()
    {
        if (residents != null)
            return;
        lanternOptics = new LanternOptics(firstQuay, Passage.disposition);
        firstQuay.SetLanternService(Passage.disposition);
        firstQuay.ShowAftermath(Passage.disposition, Passage.returnPhase);
        dawnport.Civic.ReturnShift = Passage.disposition != 0;
        residents = new LanternResidents(firstQuay, quality);
        if (Passage.Returning)
            returnCargo = new LanternCargo(firstQuay, Passage.PublicBand);
    }

    void UpdateLanternWard(float dt, Vector3 focus, float rain)
    {
        if (residents == null || firstQuay == null)
            return;
        lanternOptics.Frame(
            conversationCamera || sennCameraLive || localView,
            speakingToOran,
            preferences.motion && quality > 0,
            firstQuay.SupplyGridLive,
            localView ? localPortrait : null
        );
        firstQuay.TickAftermath(dt);
        firstQuay.SetClinicCircuit(Passage.circuit);
        if (!FirstLightActive && dialogue?.LocalReply == true)
            dialogue.Tick(dt, preferences.effects);
        residents.LocalVoice = dialogue?.LocalReply == true ? dialogue.Voice : -1;
        residents.Tick(
            dt,
            focus,
            quality,
            rain,
            Passage.LocalMinutes,
            Passage.disposition,
            Passage.returnPhase
        );
    }

    bool ReturnInvitationTick(float delta)
    {
        if (RallyActive || StormbreakActive || inTidal)
        {
            returnOffer = false;
            dialogue?.Stop();
            return false;
        }
        if (paused || VoyagerMenuOpen)
            return true;
        UpdateVoice(Mathf.Clamp(delta, 0, .1f));
        if (FirstLightUse)
            BeginLanternSteps(false);
        else if (ReturnBack)
        {
            returnOffer = false;
            dialogue?.Stop();
            Controls.SuppressUntilNeutral();
            Toast("Lantern Steps is available from Pause.");
        }
        return true;
    }

    void BeginLanternSteps(bool atCounter)
    {
        if (!CanVisitLantern || StormbreakActive || RallyActive || inTidal)
        {
            Toast("Finish the current flight operation to return to Senn.");
            return;
        }
        if (!StageRescueFlight())
            return;
        var home = expedition.planets.Find(p => p.key == "HOME");
        if (home == null)
            return;
        ClearFirstLight();
        ClearDawnport();
        var f = Passage;
        f.onShore = true;
        f.lift = 1;
        f.blinds = true;
        f.sprint = false;
        f.civic ??= new FirstLightCivicState();
        StartFirstLightAssets();
        dawnport = new Dawnport(home, f.civic);
        AttachFirstLightQuay();
        ParkFirstLightRover(home, firstQuay.World(Spot.Street));
        f.localFeet = atCounter ? new Vector3(18.35f, 0, 11.4f) : new Vector3(13.65f, 0, -1.78f);
        f.yaw = atCounter ? 90 : 16;
        f.pitch = atCounter ? 5 : 7;
        curtainOpen = 1;
        chapterBanner = toastTime = 0;
        firstQuay.Tick(0, 1, 1, 1, FirstLightFront);
        CloseVoyager();
        EnterFirstLightInterior();
        FocusFirstLightInterior(0);
        FirstLightInteriorTick(.02f, false);
        if (atCounter && (f.returnPhase == 0 || f.returnPhase >= 3))
            ReturnInteraction();
        SaveCampaign();
    }

    void LeaveLanternSteps()
    {
        if (Passage?.Returning != true)
            return;
        Passage.atPanel = false;
        Passage.onShore = false;
        LeaveFirstLightInterior();
        dialogue?.Stop();
        conversationCamera = localView = false;
        returnCargo?.Dispose();
        returnCargo = null;
        firstVessel?.Dispose();
        firstVessel = null;
        firstSound?.Dispose();
        firstSound = null;
        dawnport.Civic.MeetSteward(Vector3.zero, false, -1, true);
        dawnport.Civic.SennSpeakingTime = -1;
        dawnport.Civic.SennVoice = 0;
        residents?.AddressClerk(Vector3.zero, 0, -1);
        RoverPose(0);
        CloseVoyager();
        RoverCamera(1);
        SaveCampaign();
        Toast("Survey 06 ready. Return to Lantern Steps from Pause.");
    }

    Vector3 ReturnObjective()
    {
        var f = Passage;
        switch (f.returnPhase)
        {
            case 1:
                return firstQuay.World(
                    f.PublicBand ? firstQuay.LanternDesk : firstQuay.RecorderWinch
                );
            case 2:
                return firstQuay.World(
                    f.PublicBand ? firstQuay.ReliefTable : firstQuay.LanternDesk
                );
            case 4:
                return Pos(player);
            default:
                return firstQuay.World(Spot.Counter);
        }
    }

    void TryLanternChat() => TryLanternChat(FirstFeet);

    void TryLanternChat(Vector3 feet)
    {
        if (residents != null && residents.TryChat(feet, out string reply))
        {
            string bank =
                Passage.disposition == 0 ? "street"
                : Passage.PublicBand ? (Passage.returnPhase < 3 ? "evacuate" : "reopen")
                : (Passage.returnPhase < 3 ? "static" : "reply");
            dialogue ??= new LanternDialogue();
            dialogue.Start(
                bank,
                preferences.effects,
                residents.LastSpeaker,
                residents.LastSpeakerName
            );
            if (dialogue.Ready)
            {
                localPortrait = firstQuay.Local(residents.LastSpeaker);
                localView = Passage.Returning && preferences.motion;
                storyFeedbackSeconds = firstRadioSeconds = 0;
                return;
            }
            storyFeedback = reply;
            storyFeedbackSeconds = 4;
            FirstLightSay("LANTERN STEPS", reply);
        }
    }

    void ReturnInteraction()
    {
        var f = Passage;
        bool publicBand = f.PublicBand;
        float distance = Vector3.Distance(FirstFeet, ReturnObjective());
        if (conversationCamera && dialogue?.Speaking == true)
        {
            dialogue.Stop();
            conversationCamera = false;
            newInteriorCamera = true;
            return;
        }
        if (
            (f.returnPhase == 1 || f.returnPhase == 2 || f.returnPhase == 4)
            && Vector3.Distance(FirstFeet, firstQuay.World(Spot.Counter)) < 2.3f
        )
        {
            string reminder =
                f.returnPhase == 4
                    ? (publicBand ? "publicMemory" : "privateMemory")
                    : (publicBand ? "publicBrief" : "privateBrief");
            Speak(reminder, true);
            return;
        }
        if (
            f.returnPhase == 2
            && publicBand
            && Vector3.Distance(FirstFeet, firstQuay.World(firstQuay.LanternDesk)) < 2.3f
        )
        {
            Speak("publicDesk", true, true);
            return;
        }
        if (distance > (f.returnPhase == 4 ? 4.2f : 2.3f))
        {
            TryLanternChat();
            return;
        }
        switch (f.returnPhase)
        {
            case 0:
                f.returnPhase = 1;
                Speak(publicBand ? "publicBrief" : "privateBrief", true);
                break;
            case 1:
                f.returnPhase = 2;
                Speak(publicBand ? "publicDesk" : "privateReel", publicBand, publicBand);
                returnCargo?.Collect();
                firstSound.Counter(FirstFeet, preferences.effects * .58f);
                break;
            case 2:
                f.atPanel = true;
                walkVelocity = Vector3.zero;
                panelMiss = 0;
                if (!introducedPanel)
                    Speak(publicBand ? "publicClinic" : "privateDesk", false, !publicBand);
                introducedPanel = true;
                FocusReturnPanel();
                break;
            case 3:
                if (!f.CloseReturn())
                    return;
                if (publicBand)
                    civilization.alloy = Mathf.Min(1000000, civilization.alloy + 30);
                else
                    civilization.science = Mathf.Min(1000000, civilization.science + 45);
                Speak(publicBand ? "publicEnd" : "privateEnd", true);
                break;
            default:
                LeaveLanternSteps();
                return;
        }
        firstQuay.ShowAftermath(f.disposition, f.returnPhase);
        SaveCampaign();
    }

    void FocusReturnPanel()
    {
        var f = Passage;
        f.localFeet = f.PublicBand ? firstQuay.ReliefTable : firstQuay.LanternDesk;
        f.yaw = f.PublicBand ? 0 : 180;
        f.pitch = 3.5f;
        conversationCamera = false;
        newInteriorCamera = true;
        walkVelocity = Vector3.zero;
        previousWalkForward = f.PublicBand ? firstQuay.Root.forward : -firstQuay.Root.forward;
    }

    void ReturnPanelTick(float dt)
    {
        var f = Passage;
        panelMiss = Mathf.Max(0, panelMiss - dt);
        if (ReturnBack)
        {
            f.atPanel = false;
            newInteriorCamera = true;
            SaveCampaign();
            return;
        }
        int direction =
            (MenuRight || GameKeyDown(KeyCode.D) || GameKeyDown(KeyCode.RightArrow) ? 1 : 0)
            - (MenuLeft || GameKeyDown(KeyCode.A) || GameKeyDown(KeyCode.LeftArrow) ? 1 : 0);
        if (direction != 0)
        {
            f.TurnDial(direction);
            panelMiss = 0;
            voyagerAudio?.Cue("timing", FirstFeet);
        }
        if (FirstLightUse || PadDown(PilotInput.Button.Cross) || GameKeyDown(KeyCode.Return))
        {
            if (!f.ConnectCircuit())
            {
                panelMiss = .85f;
                firstSound.Counter(FirstFeet, preferences.effects * .45f);
            }
            else
            {
                panelMiss = 0;
                voyagerAudio?.Cue("success", FirstFeet);
                if (f.returnPhase == 3)
                {
                    firstQuay.ShowAftermath(f.disposition, f.returnPhase);
                    Speak(
                        f.PublicBand ? "publicLive" : "privateLive",
                        !f.PublicBand,
                        !f.PublicBand
                    );
                    newInteriorCamera = true;
                }
                SaveCampaign();
            }
        }
        if (f.atPanel)
        {
            var up = firstQuay.Root.up;
            var facing = f.PublicBand ? firstQuay.Root.forward : -firstQuay.Root.forward;
            var eye = FirstFeet + up * 1.63f - facing * .13f;
            cam.transform.SetPositionAndRotation(
                eye,
                Quaternion.LookRotation(facing - up * .09f, up)
            );
            cam.fieldOfView = 58;
            returnCargo?.Hide();
            expedition.Crew.gameObject.SetActive(false);
            residents.AddressClerk(
                eye,
                dialogue?.Oran == true ? dialogue.Voice : 0,
                dialogue?.Oran == true ? dialogue.Clock : -1
            );
        }
        else
            expedition.Crew.gameObject.SetActive(true);
    }
}
