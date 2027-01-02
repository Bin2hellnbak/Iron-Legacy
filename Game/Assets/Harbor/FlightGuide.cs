using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Titanium.Harbor
{
    // Multiplayer owns the roster. Ignore inactive or disconnected pilots.
    internal static class PilotContacts
    {
        static readonly HashSet<Transform> contacts = new();
        public static void Join(Transform pilot) { if (pilot) contacts.Add(pilot); }
        public static void Leave(Transform pilot) => contacts.Remove(pilot);
        internal static bool Live(Transform pilot) => pilot && contacts.Contains(pilot) && pilot.gameObject.activeInHierarchy;

        internal static Transform Closest(Transform self)
        {
            contacts.RemoveWhere(t => !t);
            Transform nearest = null;
            float best = float.PositiveInfinity;
            foreach (var t in contacts)
            {
                if (!Live(t) || t == self || t.IsChildOf(self)) continue;
                float distance = (self.position - t.position).sqrMagnitude;
                if (distance < best) { nearest = t; best = distance; }
            }
            return nearest;
        }
    }

    internal sealed class FlightGuide
    {
        readonly HarborWalk p;
        readonly Action<string> say;
        public Vector3 Point { get; private set; }
        public string Label { get; private set; }
        public bool Active { get; private set; }
        public Vector3 Desired { get; private set; }
        Transform contact;
        bool tracking, landing, fitting;
        float elapsed, altitude;
        enum Leg { Rise, Cross, Approach }
        Leg leg;

        public FlightGuide(HarborWalk player, Action<string> reply) { p=player; say=reply; }
        public void Cancel() { Active=landing=fitting=false; Desired=Vector3.zero; }
        public void Clear() { Cancel(); Label=null; tracking=false; contact=null; }

        bool Mark(string place)
        {
            var pads=CoastalCity.Pads;
            Transform peer=null;
            Vector3 point;
            string name=place;
            switch(place)
            {
                case "waypoint": case "marker":
                    if (Label!=null && (!tracking || PilotContacts.Live(contact))) return true;
                    say("Set a waypoint first."); return false;
                case "nearest player": case "closest player":
                    peer=PilotContacts.Closest(p.transform);
                    if (!peer) { say("No other player is connected."); return false; }
                    point=peer.position; name="Pilot"; break;
                case "here": point=p.transform.position; name="Beacon"; break;
                case "there": case "ahead": case "":
                    var camera=p.View.transform;
                    if (!Physics.Raycast(camera.position,camera.forward,out var hit,650,1,QueryTriggerInteraction.Ignore))
                    { say("Aim at a surface and say set waypoint."); return false; }
                    point=hit.point+hit.normal; name="Beacon"; break;
                case "spawn": case "home": case "base": point=p.Crew.Start; name="North Quay"; break;
                case "gantry": case "workshop":
                    if(!ServiceBay.Built) { say("Build a gantry first."); return false; }
                    point=ServiceBay.Pad-ServiceBay.Turn*Vector3.forward*3; name="Workshop"; break;
                case "marina": point=new(168,0,56); name="Marina"; break;
                case "meridian": case "pad one": case "pad 1": point=pads[0]; name="Meridian 01"; break;
                case "pad two": case "pad 2": point=pads[1]; name="Meridian 02"; break;
                case "tideway": case "pad three": case "pad 3": point=pads[2]; name="Tideway 03"; break;
                case "pad four": case "pad 4": point=pads[3]; name="Tideway 04"; break;
                case "nearest pad": case "nearest landing pad":
                    point=pads[0];
                    foreach(var pad in pads)
                        if(Vector3.Distance(pad,p.transform.position)<Vector3.Distance(point,p.transform.position)) point=pad;
                    name="Pad "+(Array.IndexOf(pads,point)+1); break;
                default: say("Try home, the marina, pad one through four or the nearest player."); return false;
            }
            Cancel();
            Label=name;
            Point=point;
            contact=peer;
            tracking=peer!=null;
            return true;
        }

        public bool Command(string words)
        {
            switch(words)
            {
                case "stop": case "cancel": case "cancel autopilot": case "hover":
                    Cancel(); say("Manual control."); return true;
                case "clear waypoint": case "remove waypoint":
                    Clear(); say("Waypoint cleared."); return true;
                case "land": case "land here":
                    if (!p.Flying) { say("Flight is off."); return true; }
                    if (!Physics.Raycast(p.transform.position+Vector3.up,Vector3.down,out var hit,600,1,QueryTriggerInteraction.Ignore)
                        || hit.normal.y<.8f || hit.point.y<-.5f)
                    { say("No safe landing surface below."); return true; }
                    Clear(); Point=hit.point; Label="Landing"; Begin(true); return true;
                case "take off": case "takeoff": case "fly":
                    Clear(); Point=p.transform.position+Vector3.up*5; Label="Lift"; Begin(false); return true;
            }
            if(words=="fly home" || words=="take me home") words="fly to home";
            var action=Regex.Match(words,@"^(fly me to|fly to|take me to|go to|mark|set (?:a )?waypoint)(?: (.*))?$");
            if (!action.Success) return false;
            string place=Regex.Replace(action.Groups[2].Value,@"^(?:(?:to|at|on|for|the|my) )+","");
            if (!Mark(place)) return true;
            if (words.StartsWith("mark") || words.StartsWith("set")) say(Label+" marked.");
            else Begin(false);
            return true;
        }

        void Begin(bool land)
        {
            if (p.Falls.Locked || p.Fitting) { say("Wait until the suit is ready."); return; }
            fitting=!p.Rig.Outfit.Equipped;
            if(fitting)
            {
                p.Delivery.Begin();
                if(!p.Delivery.Active) { say("Stand on solid ground to call the suit."); return; }
            }
            else if(!p.Flying) p.ToggleFlight();
            Active=true;
            landing=land;
            elapsed=0;
            leg=Leg.Rise;
            altitude=Mathf.Max(p.transform.position.y,Point.y+5,125);
            say(land ? "Landing." : fitting ? "Calling the suit. Destination, "+Label+"." : "On course for "+Label+".");
        }

        public void Plan(float dt)
        {
            if(tracking)
            {
                if(!PilotContacts.Live(contact)) { Clear(); say("Player disconnected. Manual control."); return; }
                Point=contact.position;
            }
            if (!Active || p.Fitting) return;
            if(fitting) { fitting=false; if(!p.Flying) p.ToggleFlight(); }
            if(!p.Flying || p.Falls.Locked) { Cancel(); return; }
            if((elapsed+=dt)>80) { Cancel(); say("Route timed out. Manual control."); return; }
            var pos=p.transform.position;
            Vector3 goal=Point+Vector3.up*(landing ? 0 : 3);
            var flat=Vector3.ProjectOnPlane(goal-pos,Vector3.up);
            if (leg==Leg.Rise)
            {
                if (flat.magnitude<1 || !Physics.SphereCast(pos+Vector3.up,.85f,(goal-pos).normalized,
                    out _,(goal-pos).magnitude,1,QueryTriggerInteraction.Ignore)) leg=Leg.Approach;
                else if(pos.y>=altitude-.5f) leg=Leg.Cross;
            }
            if(leg==Leg.Cross && flat.magnitude<.7f) leg=Leg.Approach;
            var target=leg==Leg.Rise ? new Vector3(pos.x,altitude,pos.z) :
                leg==Leg.Cross ? new Vector3(goal.x,altitude,goal.z) : goal;
            var delta=target-pos;
            float range=delta.magnitude;
            if (leg==Leg.Approach && range<(landing?.22f:.48f))
            {
                if(landing) p.ToggleFlight();
                Cancel();
                say("Arrived. Manual control."); return;
            }
            float speed=Mathf.Min(26,range*1.7f,Mathf.Sqrt(36*range));
            if (landing) speed=Mathf.Min(speed,7);
            Desired=delta.normalized*speed;
            if(Physics.SphereCast(pos+Vector3.up,.55f,delta.normalized,out var wall,
                Mathf.Min(range,speed*speed/46+1.6f),1,QueryTriggerInteraction.Ignore) && !landing)
            {
                if(wall.distance<1.2f) { Cancel(); say("Route obstructed. Manual control."); }
                else Desired=Vector3.ClampMagnitude(Desired,Mathf.Sqrt(32*(wall.distance-1)));
            }
        }
    }
}
