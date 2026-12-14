using System;
class ScoreTest {
 static void Check(bool ok) { if(!ok) throw new Exception("Resultado incorrecto"); }
 static void Main(){
 var s = new PracticeScore();
 Check(!s.Pass(true));
 for(int i=0;i<100;i++) s.Record(.01f,15,5,2,80);
 Check(s.Pass(true) && !s.Pass(false) && s.Quality==100);
 s.UnsafeStarts++;
 Check(!s.Pass(true));
 s=new PracticeScore();
 s.Record(1,15,5,3,0);
 Check(!s.Pass(true));
 s.Record(3,15,5,3,50);
 Check(s.Percent(s.PaceTime)==75 && s.Pass(true));
 s.Interruptions=12;
 Check(s.Flow==0);
 s.Record(10,80,40,22,500);
 Check(!s.Pass(true));
 Console.WriteLine("OK - 7 pruebas");
 }
}