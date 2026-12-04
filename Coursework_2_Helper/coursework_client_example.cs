/**
 * This is an example file that demonstrates the basics of setting up
 * the client side of the flight simulator. It is not intended as a solution
 * but part of the solution, that demonstrates the network connection, and
 * message serialisation / deserialisation.
 * you should take this code and use it to help you build a GUI that implements
 * a lot of the techniques to solve the coursework.
---------------------------------------------------------------------------------------------
 * The stages that this code goes through are as follows:
 * 1) This program connects to the flight simulator (make sure you start listening first)
 * 2) This program sends a "hello from client" string (not needed, but it's a good way
 * to see it's working)
 * 3) This program creates a new thread - using the static function Listen - which will read
 * the incoming messages
 * 4) This program starts the thread by passing the network stream set up in step 1)
 * 5) This program's main thread then asks the user to enter a throttle and a pitch
 * 6) The entered values are serialised into a JSON string and sent to the flight simulator.
 * 7) Both threads are looping, so they constantly update until you quit.
 --------------------------------------------------------------------------------------------
 */

using System.Text;
using System.Net.Sockets;
using Messaging;
using System.Text.Json;
using System.Text.Json.Serialization;

const int PORT = 9999;
const string IP_ADDRESS = "192.168.174.1";

//string interpolation allows us to print variables in the message - note the $ at the start
Console.WriteLine($"Connecting to {IP_ADDRESS} on port {PORT}");

//set up and connect in one go. Note that we use a string here
TcpClient client = new TcpClient(IP_ADDRESS, PORT);

NetworkStream stream = client.GetStream();
//this is just a test - it doesn't actually benefit the coursework, but
//you should see the message come up in the flight simulator
string message = "Hello from client";

byte[] data = Encoding.ASCII.GetBytes(message);
stream.Write(data, 0, data.Length);

//If we want to have the listener on a different thread (so that we don't get blocked with lots of messages)
//we declare a thread here to deal with it. This is also demonstrated in the messenger program
Thread listeningThread = null;

// we can set up the listener to deal with the incoming data.
//we just need to have the code in a function. In this example, the function is called Listen.
//we can either pass the stream as an argument (See lecture 8 slide 10)
// or we could put all this code and the function in the same class (see MessengerSolution)
listeningThread = new Thread(new ParameterizedThreadStart(NetworkHandler.Listen));
listeningThread.Start(stream);

// declare some variables we use
Messaging.ControlsUpdate controlUpdate;
string jsonString;


//Now the listener has started, we can ask the client to type some data to send
while (true)
{
    double newThrottle = 0;
    double newElevatorPitch = 0;
    Console.WriteLine("Please enter new throttle value (0-100):");
    newThrottle = Double.Parse(Console.ReadLine());
    Console.WriteLine("Please enter new elevator pitch value (-5 to 5):");
    newElevatorPitch = Double.Parse(Console.ReadLine());

    //construct and send a message to the flight simulator to update the controls.
    controlUpdate = new Messaging.ControlsUpdate(newThrottle, newElevatorPitch);
    //now we turn it into JSON
    jsonString = JsonSerializer.Serialize(controlUpdate, AppJsonContext.Default.ControlsUpdate);

    //then we send the jsonString
    data = Encoding.ASCII.GetBytes(jsonString);
    stream.Write(data, 0, data.Length);
       
}

public class NetworkHandler{
    /**
    * This is the function that we call for ListeningThread to read incoming messages.
    * Because reading incoming messages is a blocking call, we spin off a thread to allow
    * our main thread to continue to do things.
    * You Just need to figure out how to pass the stream to the thread.
    * in this example, we pass it as an object argument (lecture 8 slide 10)
    */
    public static void Listen(Object objStream){
        //we cast it to a network stream
        NetworkStream stream  = objStream as NetworkStream;
        while(true){
            byte[] buffer = new byte[256];
            int num_bytes = stream.Read(buffer, 0, 256);
            string response = Encoding.ASCII.GetString(buffer, 0, num_bytes);
            Console.WriteLine("Received message: " + response);
            //we can decode to a TelemetryUpdate object here if we want.
            Messaging.TelemetryUpdate telemetryUpdate = JsonSerializer.Deserialize(response,  AppJsonContext.Default.TelemetryUpdate);
            Console.WriteLine("Testing decode: " + telemetryUpdate.Speed);
            //update your GUI here
        }
    }
}


/**
 * C# throws a tantrum if we don't specify the way that we can serialise
 * and deserialise the JSON. You can see here that I have added the context
 * for ControlsUpdate. If you add another line for the TelemetryUpdate, then
 * you can use that too. Note on line 71 that we reference this class to ensure
 * that serialisation is in the right format.
 */
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.PascalCase)]
[JsonSerializable(typeof(ControlsUpdate))]
[JsonSerializable(typeof(TelemetryUpdate))]
 internal partial class AppJsonContext:JsonSerializerContext{}

/**
 * In this namespace we set up our messaging structure for the JSON
 * these are taken from the coursework file.
 * We want to serialise/deserialise these into JSON to send and
 * recieve messages.
 * It's important that we get this correct as this is the key
 * protocol for the flight simulator to understand us so case 
 * sensitivity matters.
 */
namespace Messaging{
    public class ControlsUpdate
    {
        //these need to be public properties
        //see slide 26 of Lecture 9 Sockets & Serialisation.pptx 
        public double Throttle {get; set;} = 0;
        public double ElevatorPitch {get; set;} = 0;

        //Constructor for the class
        public ControlsUpdate(double newThrottle, double newElevatorPitch)
        {
            Throttle = newThrottle;
            ElevatorPitch = newElevatorPitch;   
        }
    }

    public class TelemetryUpdate
    {
        /**
         * Initially, these properties were copied from the coursework brief. I just added {get;set;}
         * to them to make them public properties. Now they will work with the JSON.
         */
        public double Altitude {get; set;} = 0;  
        //Altitude in ft.
        public double Speed {get; set;} = 0;   
        //Plane's speed in Knts. 
        public double Pitch {get; set;} = 0;   
        //Plane's pitch in degrees relative to horizon. Positive is planes pointing upwards, negative plane points 
        //downwards. public double VerticalSpeed;   
        //Plane's vertical speed in Feet per minute.
        public double Throttle {get; set;} = 0;   
        //Current throttle setting as a percentage (i.e., 0% no throttle, 100% full throttle).
        public double  ElevatorPitch {get; set;} = 0;   
        //Current Elevator Pitch in degrees. Positive creates upwards lift, negative downwards.
        public int WarningCode {get; set;} = 0;   
        //Warning code: 0 - No Warnings; 1 - Too Low (less than 1000ft); 2 - Stall.   
    }
}
