using System;
namespace principia.ksp_plugin_adapter {
    public class PrincipiaPluginAdapter {
        bool time_is_advancing_;
        public bool Skip, Running=true, Advance=true, KeptPart=true;
        public int Advances, Cleanups;
        bool PluginRunning(){return Running;}
        void AdvanceTime(){++Advances;KeptPart=true;}
        void Precalc(){
            if(!PluginRunning())return;
            if(Skip)Console.WriteLine("Skipping AdvanceTime and SetBodyFrames while waiting for the vessel to be fully ready (see #1421).");
            else {
                time_is_advancing_=Advance;
                if(time_is_advancing_)AdvanceTime();
            }
        }
        void AfterPhysics(){
            if(!time_is_advancing_)return;
            if(!KeptPart)throw new Exception("vessel.cpp:178 !parts_.empty()");
            ++Cleanups;
        }
        static int Main(){
            try {
                var p=new PrincipiaPluginAdapter();
                p.Precalc();p.AfterPhysics();
                p.Skip=true;p.KeptPart=false;
                p.Precalc();p.AfterPhysics(); // Existing orbiting vessel becomes packed.
                if(p.Cleanups!=1||p.Advances!=1)throw new Exception("Skipped frame performed cleanup");
                p.Skip=false;p.Precalc();p.AfterPhysics();
                if(p.Cleanups!=2||p.Advances!=2)throw new Exception("Normal frame did not resume");
                p.Running=false;p.KeptPart=false;p.Precalc();p.AfterPhysics();
                p.Running=true;p.Advance=false;p.Precalc();p.AfterPhysics();
                if(p.Cleanups!=2)throw new Exception("Inactive/paused plugin performed cleanup");
                Console.WriteLine("Skipped-frame regression passed; normal, paused, and disabled paths checked.");
                return 0;
            }catch(Exception e){Console.WriteLine(e.Message);return 1;}
        }
    }
}
