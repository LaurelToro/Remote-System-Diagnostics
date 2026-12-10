This program is a way to send diagnostics data between two computers over TCP. The connection itself is incredibly simple and a bit dumb; however it is robust. 

The program has three main parts:
1)	Connection
2)	Data gathering
3)	UI
These could all technically work independently if you wanted to tweak the code to do that, however in its current form its all very intertwined. 
###Connection
The connection part is split into two connectors, one is for the “server”, the other is for the “client”. The server is the one that receives the data while the client is the one that gathers data and sends it to the user. The server can just run 24/7, when its not actively receiving data, it’s just idling.
The client is a bit more special as it was designed to run via task-scheduler, once every 6 minutes. After an hour it’ll automatically attempt to send the data to the server. If the server isn’t running, it’ll just hold until the server is running. 
#The only thing that is required is that your client and server are connected via LAN and have a static IP. The server is by default set to 192.168.50.1, so that’s where the client is trying to send data. The server is actively listening to anything on port 5000, so the only connection you would have to change is in the client code.  
###Data gathering
The data-gathering part of this program just uses a couple of various .NET environment checkers, with the expectation of CPU and disk storage as those two needed some more tweaking.
Specifically, the CPU part works in a bit of a different way then every other part of the data gathering process. It runs a test and writes what the current CPU usage % is to a .txt file. It will rerun the test after 30 seconds if the CPU usage was above 90% and write it with a little note/warning, detailing the CPU usage % and the time.
After 10 tests (not counting the high CPU warnings) the program will write a larger system info file which then gets to the server.
This contains various system info like name, user currently logged on, up-time, storage, and the average of the ten CPU tests that was run. 
###UI
The UI is just a fancier way to look through the files the program produces. It writes a new .txt file for each system diagnostics it receives.
It catalogs them by time received and the UI simply just looks through it and reads the newest 5 .txt files.
It will also provide a warning if the CPU usage was ever above 90% and if you launch the server as a .exe it will tell you if it’s running or not.
It will also tell you when the next file is expected to come. 


