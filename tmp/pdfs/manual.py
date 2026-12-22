from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics as fm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.utils import simpleSplit,ImageReader
from pypdf import PdfReader
for n,f in [('R','segoeui'),('B','segoeuib')]:fm.registerFont(TTFont(n,'C:/Windows/Fonts/'+f+'.ttf'))
path='output/pdf/Ghost-in-the-Suite-Project-Documentation.pdf'
c=canvas.Canvas(path,pagesize=(595,842))
c.setTitle('Ghost in the Suite | Project Documentation')
c.setAuthor('Ghost in the Suite')
dark='#102735';teal='#006B68';gray='#405665';mint='#70E4CB'
def box(x,y,w,h,color):
 c.setFillColor(color);c.rect(x,842-y-h,w,h,stroke=0,fill=1)
def txt(x,y,t,size=11,font='R',color=dark):
 c.setFillColor(color);c.setFont(font,size);c.drawString(x,842-y,t)
 assert x+fm.stringWidth(t,font,size)<589,t
def para(y,t,x=42,w=511,size=12,lead=18):
 for s in simpleSplit(t,'R',size,w):
  txt(x,y,s,size,'R',gray);y+=lead
 return y
def page(i,num,title,tag):
 box(0,0,595,49,dark);box(0,0,7,49,mint)
 txt(42,30,'GHOST IN THE SUITE',11,'B','white');txt(421,30,'FALL 2026   /   GAME PROJECT',9,'B',mint)
 txt(42,81,num+'   /   '+tag,10,'B',teal);txt(42,119,title,29,'B')
 box(42,796,511,1,'#B2C8CC');txt(42,818,'THE RESTRICTED OFFICE     /     PROJECT DOCUMENTATION',9,'B',gray);txt(518,818,f'{i:02} / 04',9,'B',teal)
 key='p'+str(i);c.bookmarkPage(key);c.addOutlineEntry(title+'   /   '+tag,key)
def shot(name,y):
 img=ImageReader('Documentation/Screenshots/'+name+'.png');w,h=img.getSize();height=511*h/w
 c.drawImage(img,42,842-y-height,511,height);return y+height
def cap(y,title,desc):
 txt(42,y+18,title,11,'B',teal)
 return para(y+34,desc,size=10.5,lead=14)
page(1,'01','Project Description','SINGLE-PLAYER STEALTH')
txt(42,158,'Ghost in the Suite',20,'B',teal)
y=para(184,'You have ten minutes to steal a confidential server file from AETHER CORP and escape through the emergency exit. As a covert operative, you slip past a reception desk, search the office wings and climb to a restricted floor where a locked safe and a live camera network stand between you and the file.')
y=para(y+10,'Before entering, you study the floor plan and choose one ability for the entire mission. Inside, you can crouch behind cover, hide in lockers or throw a decoy to draw a guard away. Searching a cabinet quietly takes two seconds. Rushing it takes less than one, but the noise can bring a guard to your hiding place.')
y=para(y+10,'The theme “Less Is More” comes down to deciding when to spend your only use of that ability. Do you use it to finish a risky search or save it for the escape? Cold lighting, sweeping cameras and a ticking clock build tension until you finally reach the exit.')
assert y<474,y
end=shot('Choice',474)
cap(end,'The pre-mission choice','Disguise, Hack and Jam each offer a different way past security. You can take only one.')
c.showPage()
page(2,'02','Screenshots','ENVIRONMENT AND CHARACTERS')
y=shot('04_office_wing',139)
cap(y,'01    Environment  /  Office wing','Desk partitions provide cover, while a wall-mounted camera watches the open floor.')
y=shot('Lobby',486)
cap(y,'02    Characters  /  Lobby patrol','The operative faces reception as a guard patrols on the left. The HUD shows detection, time and remaining chances.')
c.showPage()
page(3,'02','Screenshots','IMPORTANT GAMEPLAY MOMENTS')
y=shot('Safe',143)
cap(y,'03    Puzzle  /  Opening the executive safe','After finding both fragments, the player can read the four-digit code and enter it at the keypad. The code changes each run.')
y=shot('Results',470)
cap(y,'04    Extraction  /  Mission results','A successful escape earns a rank based on time, remaining chances and unused decoys. This scripted test run earned an S rank.')
c.showPage()
page(4,'03','User Manual','WINDOWS   /   KEYBOARD AND MOUSE')
def sub(y,t):txt(42,y,t,15,'B',teal)
sub(151,'Start the mission')
y=para(172,'Extract the ZIP and keep all files together. Open GhostInTheSuite.exe and select Start Mission. Hold M during the briefing to view the map. Pick one ability and select Deploy to Level 1.',size=11,lead=15)
box(42,220,511,61,'#E7F4F1')
for i,(a,b) in enumerate([('Disguise','Guards ignore you for 12 seconds. Cameras stay active.'),('Hack','Cameras stop detecting you for 20 seconds. Guards stay alert.'),('Jam','Block both guards and cameras for 6 seconds.')]):
 txt(53,236+17*i,a,10.5,'B',teal);txt(128,236+17*i,b,10.5)
sub(308,'Controls')
for i,(a,b) in enumerate([('W A S D  /  Mouse','Move and look around.'),('Shift  /  C','Hold Shift to sprint or C to crouch.'),('F','Face a door and press F to open or close it.'),('E','Hold to search or use the panel. Tap for lockers, the safe or the file.'),('Shift + E','Rush a search. Watch the noise gauge and detection meter.'),('G  /  Q','Throw a decoy or use your ability once before detection reaches 100%.'),('M  /  Tab  /  Esc','Hold M for the map. Tab toggles objectives. Esc closes a panel or pauses the game.')]):
 y=319+i*23
 if i%2==0:box(42,y,511,23 if i<6 else 35,'#EFF4F6')
 txt(52,y+15,a,10,'B');para(y+15,b,160,386,10,12)
sub(542,'How to win')
y=565
for i,t in enumerate(['Pass reception. Search marked cabinets in the corridors and both office wings for the keycard, code fragments A and B, and file location intel. Check progress with Tab.','Climb the central stairs. Enter the east safe room and press E at the safe. Enter the four digits in A–B order, including any leading zero.','In the west security room, hold E at the panel for four seconds. Take the file from the central vault within 40 seconds. If cameras restart, wait for the panel to recharge.','Follow the north corridor. Open the emergency door and step onto the exit pad within 90 seconds or before lockdown, whichever comes first.']):
 txt(42,y,str(i+1).zfill(2),11,'B',teal);y=para(y,t,71,478,10.7,14)+7
assert y<742,y
box(42,742,511,42,dark)
para0='Each capture costs one chance. Lose all three or run out of time and the mission ends.'
txt(52,759,para0,10,'R','white');txt(52,775,'Choose Retry Mission to try again or return to the main menu to change abilities.',10,'R','white')
c.showPage();c.save()
r=PdfReader(path)
for p in r.pages: print(len(p.extract_text()),len(p.images))

