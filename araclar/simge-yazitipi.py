"""Tidebar'ın kendi simge yazı tipini üretir. Gerekenler: pip install fonttools shapely
Kullanım: python araclar/simge-yazitipi.py src/Tidebar.App/Gorsel/TidebarSimge.ttf [onizleme.svg]

Her simge 24x24 ızgarada, tek kalınlıkta ve yuvarlak uçlu çizgilerle çizilir. Kod noktaları Windows'un
simge yazı tipindekilerle aynıdır; burada olmayan bir simge oradan gelir. Dolu biçimi F0000 + kod noktasındadır."""
import math, sys
from shapely.geometry import LineString, Point, Polygon, MultiPolygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

K = 0.85  # yarım çizgi kalınlığı
S = {}

def yay(x, y, r, a, b, n=28):
    return [(x + r * math.cos(math.radians(a + (b - a) * i / n)), y + r * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + 1)]
def daire(x, y, r): return ('k', yay(x, y, r, 0, 360, 48))
def kapali(*p): return ('k', list(p) + [p[0]])
def cizgi(*p): return ('c', list(p))
def nokta(x, y, r=1.15): return ('d', Point(x, y).buffer(r, 12))
def dolu(*p): return ('d', Polygon(p).buffer(0.4, 6))
def kutu(x, y, g, b, r=2.5):
    return ('k', yay(x+r, y+r, r, 180, 270, 6) + yay(x+g-r, y+r, r, 270, 360, 6) + yay(x+g-r, y+b-r, r, 0, 90, 6) + yay(x+r, y+b-r, r, 90, 180, 6) + [(x, y+r)])
def dalga(x, y, g, h=1.6, tur=2, n=40):
    return ('c', [(x + g*i/n, y + h*math.sin(2*math.pi*tur*i/n)) for i in range(n+1)])
def damla(x, y, r):  # ucu yukarıda su damlası
    return ('k', [(x, y - 2.05*r)] + yay(x, y, r, -28, 208, 30) + [(x, y - 2.05*r)])
def bulut(dx=0, dy=0):
    return ('k', [(p+dx, q+dy) for p, q in yay(7.2, 14.2, 3.8, 90, 252, 14) + yay(12, 10.2, 5, 190, 338, 18) + yay(17.2, 14.2, 3.8, -82, 90, 14) + [(7.2, 18)]])
def yildiz(x, y, r, i=.48, u=5):
    return kapali(*[(x + (r if k % 2 == 0 else r*i)*math.sin(math.pi*k/u), y - (r if k % 2 == 0 else r*i)*math.cos(math.pi*k/u)) for k in range(2*u)])

def ekle(kod, *p): S[kod] = p

ekle(0xE711, cizgi((6,6),(18,18)), cizgi((18,6),(6,18)))
hop = kapali((3.5,9.5),(7,9.5),(11.5,5.5),(11.5,18.5),(7,14.5),(3.5,14.5))
ekle(0xE767, hop, cizgi(*yay(11.5,12,4.2,-48,48)), cizgi(*yay(11.5,12,8.2,-48,48)))
ekle(0xE74F, hop, cizgi((15.5,9.5),(20.5,14.5)), cizgi((20.5,9.5),(15.5,14.5)))
ekle(0xE74D, cizgi((4,6.8),(20,6.8)), cizgi((9,6.5),(9.6,4),(14.4,4),(15,6.5)), kapali((5.8,7),(7,20),(17,20),(18.2,7)), cizgi((10,11),(10.3,16)), cizgi((14,11),(13.7,16)))
ekle(0xE7C4, kutu(3,4,11.5,9), kutu(9.5,11,11.5,9))
ekle(0xE945, kapali((13.5,3),(5.5,13.5),(11,13.5),(10,21),(18.5,10),(12.8,10)))
ekle(0xE8C8, kutu(8.5,8.5,11.5,11.5), cizgi((5.5,15.2),(4.5,15),(4,14),(4,6),(4.6,4.6),(6,4),(14,4),(15,4.5),(15.2,5.5)))
ekle(0xE722, kapali((3,8.5),(4.5,7),(7.5,7),(9,4.5),(15,4.5),(16.5,7),(19.5,7),(21,8.5),(21,17.5),(19.5,19),(4.5,19),(3,17.5)), daire(12,13,3.6))
ekle(0xE8EF, kutu(5,3,14,18), cizgi((8.6,7.4),(15.4,7.4)), *[nokta(x,y,1) for x in (8.6,12,15.4) for y in (12,16.4)])
ekle(0xE8D6, daire(7,17.2,2.8), daire(17,15.2,2.8), cizgi((9.8,17.2),(9.8,6),(19.8,4),(19.8,15.2)))
ekle(0xE8B7, kapali((3,6.5),(4.2,5),(9,5),(11,7.5),(19.8,7.5),(21,8.8),(21,17.8),(19.8,19),(4.2,19),(3,17.8)))
ekle(0xE896, cizgi((12,3.5),(12,14.5)), cizgi((7.5,10.4),(12,14.8),(16.5,10.4)), dalga(3.5,19,17,1.1,2))
ekle(0xE898, cizgi((12,15),(12,4)), cizgi((7.5,8.2),(12,3.8),(16.5,8.2)), dalga(3.5,19,17,1.1,2))
ekle(0xE7BA, kapali((12,3.8),(21,19.6),(3,19.6)), cizgi((12,10),(12,14)), nokta(12,16.8,1))
ekle(0xE783, daire(12,12,8.8), cizgi((12,7.5),(12,12.8)), nokta(12,16.2,1.1))
ekle(0xE790, ('k', yay(12,12,8.8,60,360,40)+[(20.8,12),(20,14.4),(17.6,15),(15.6,15),(14.6,16.4),(15.6,18.6),(16.4,19.6)]), nokta(8,9.5), nokta(12.2,7.3), nokta(16.4,9.6), nokta(7.6,14))
ekle(0xE768, kapali((7.5,4.5),(19.5,12),(7.5,19.5)))
ekle(0xE769, kutu(6,4.5,3.8,15,1.4), kutu(14.2,4.5,3.8,15,1.4))
ekle(0xE893, kapali((5,5),(15,12),(5,19)), cizgi((19,5),(19,19)))
ekle(0xE892, kapali((19,5),(9,12),(19,19)), cizgi((5,5),(5,19)))
ekle(0xE721, daire(10.5,10.5,6.6), cizgi((15.4,15.4),(20.4,20.4)))
ekle(0xE70B, ('k', [(5,4),(19,4),(20,5),(20,14),(14,20),(5,20),(4,19),(4,5),(5,4)]), cizgi((8,9),(16,9)), cizgi((8,13),(12,13)), cizgi((14,19.6),(14,14),(19.6,14)))
ekle(0xE706, daire(12,12,4), *[cizgi((12+7*math.cos(a),12+7*math.sin(a)),(12+9.2*math.cos(a),12+9.2*math.sin(a))) for a in [math.pi*i/4 for i in range(8)]])
ekle(0xEC32, ('k', [(4.5,9),(16.5,9)]+yay(12.5,14,4,0,90,8)+yay(8.5,14,4,90,180,8)+[(4.5,9)]), cizgi(*yay(16.8,12.2,2.6,-90,90)), cizgi((8,3.5),(8.6,5),(8,6.4)), cizgi((12.4,3.5),(13,5),(12.4,6.4)), cizgi((4,20.6),(17,20.6)))
ekle(0xE9E9, cizgi((6,4),(6,7)), daire(6,9.4,2.2), cizgi((6,12),(6,20)), cizgi((12,4),(12,12)), daire(12,14.4,2.2), cizgi((12,17),(12,20)), cizgi((18,4),(18,5)), daire(18,7.4,2.2), cizgi((18,10),(18,20)))
ekle(0xE8EA, kutu(7,2.8,10,18.4), cizgi((10.8,17.8),(13.2,17.8)))
ekle(0xE8C1, cizgi((3,19),(7.5,7),(12,19)), cizgi((4.7,15),(10.3,15)), cizgi((13,6),(21,6)), cizgi((17,4),(17,6)), cizgi((20,6),(17.6,11),(13.6,14)), cizgi((14.6,8.6),(17,11.6),(20.6,14)))
ekle(0xE8A0, kutu(3,4.5,18,15), cizgi((9,4.8),(9,19.2)), cizgi((5.6,9),(6.4,9)), cizgi((5.6,12),(6.4,12)))
ekle(0xE88E, kutu(8,8.5,8,12.5), kapali((9.6,3),(14.4,3),(14.4,8.4),(9.6,8.4)), cizgi((12,13),(12,17)))
ekle(0xE83F, kutu(2.5,7.5,16.5,9), cizgi((21.6,10.8),(21.6,13.2)), ('g', dolu((5.4,10.2),(15.6,10.2),(15.6,13.8),(5.4,13.8))[1]))
ekle(0xE851, kutu(2.5,7.5,16.5,9), cizgi((21.6,10.8),(21.6,13.2)), dolu((5.4,10.2),(6.6,10.2),(6.6,13.8),(5.4,13.8)))
ekle(0xEA93, kutu(2.5,7.5,16.5,9), cizgi((21.6,10.8),(21.6,13.2)), dolu((11.6,9),(7.4,12.6),(10.4,12.6),(9.8,15),(14,11.6),(11,11.6)))
ekle(0xE7F4, kutu(3,4,18,12.5), cizgi((12,17),(12,20)), cizgi((8,20.2),(16,20.2)))
ekle(0xE7E8, cizgi((12,3.5),(12,11)), cizgi(*yay(12,12.6,8,-52,232,40)))
ekle(0xE78A, kutu(3,4.5,18,15), cizgi((3.2,9),(20.8,9)), cizgi((6,6.8),(6.2,6.8)))
ekle(0xE76C, cizgi((9,5),(16,12),(9,19)))
ekle(0xE76B, cizgi((15,5),(8,12),(15,19)))
ekle(0xE765, kutu(2.5,6,19,12.5), *[nokta(x,10,.95) for x in (6.4,10.1,13.9,17.6)], cizgi((8,14.6),(16,14.6)))
ekle(0xE73E, cizgi((4.5,12.6),(9.8,18),(19.8,6.6)))
ekle(0xE72E, kutu(5,10.5,14,10), cizgi((8,10.4),(8,8),*yay(12,7.6,4,180,360,20),(16,10.4)), cizgi((12,14.4),(12,16.6)))
ekle(0xE720, kutu(9,2.8,6,11.4,3), cizgi(*yay(12,11.2,6.6,0,180,28)), cizgi((12,18),(12,21)), cizgi((8.8,21),(15.2,21)))
ekle(0xE714, kutu(2.5,6,13,12), kapali((15.8,10.8),(21.2,7.6),(21.2,16.4),(15.8,13.2)))
ekle(0xF246, kutu(3,3.5,8,9.5,2), kutu(13.5,3.5,7.5,5.5,2), kutu(3,15.5,8,5,2), kutu(13.5,11.5,7.5,9,2))
ekle(0xF0E2, *[kutu(x,y,7,7,2) for x in (3.8,13.2) for y in (3.8,13.2)])
ekle(0xEF3C, cizgi((13,7.5),(16.5,11)), kapali((14.2,8.8),(17.4,4.6),(19.4,4.6),(19.6,6.8),(15.4,10)), kapali((12.8,8),(4.8,16),(4,20),(8,19.2),(16,11.2)))
ekle(0xED14, kutu(3.5,3.5,6.6,6.6,1.6), kutu(13.9,3.5,6.6,6.6,1.6), kutu(3.5,13.9,6.6,6.6,1.6), nokta(6.8,6.8,.9), nokta(17.2,6.8,.9), nokta(6.8,17.2,.9), cizgi((14.4,14.4),(16.6,14.4),(16.6,17)), cizgi((20,14.4),(20,17.4)), cizgi((14.4,20),(17,20)), nokta(20,20,.95))
ekle(0xEB42, damla(12,14.6,5.6), cizgi(*yay(12,14.6,2.9,95,165,8)))
ekle(0xEA8F, ('k', [(5,17),(6.6,14.6)]+yay(12,9.4,5.4,180,360,24)+[(17.4,14.6),(19,17),(5,17)]), cizgi(*yay(12,18,2.4,15,165,10)))
ekle(0xEA86, ('k', [(4,8),(8.2,8)]+yay(10,6.2,2.3,130,410,20)+[(16,8),(16,12)]+yay(17.8,13.9,2.3,-130,130,20)+[(16,20),(4,20),(4,8)]))
ekle(0xEA3A, daire(12,12,8.4))
ekle(0xE930, daire(12,12,8.6), cizgi((8,12.4),(11,15.2),(16.2,9.2)))
ekle(0xE9D9, cizgi((2.8,13),(7,13),(9.6,5.5),(13.4,18.5),(16,11),(17.4,13),(21.2,13)))
ekle(0xE9D5, cizgi((3.6,7),(5.4,8.8),(8.6,5)), cizgi((12,7),(20.4,7)), cizgi((3.6,16),(5.4,17.8),(8.6,14)), cizgi((12,16),(20.4,16)))
ekle(0xE9D2, cizgi((3.6,4),(3.6,20.4),(20.4,20.4)), cizgi((7.4,16),(11,11),(14.4,13.4),(19.6,6.4)))
ekle(0xE9CE, daire(12,12,8.8), cizgi(*yay(12,9.8,2.7,190,400,20),(12,13.4)), nokta(12,16.6,1.05))
ekle(0xE968, kutu(8.4,3,7.2,5.4,1.6), kutu(2.8,15.6,7,5.4,1.6), kutu(14.2,15.6,7,5.4,1.6), cizgi((12,8.6),(12,12),(6.3,12),(6.3,15.4)), cizgi((12,12),(17.7,12),(17.7,15.4)))
ekle(0xE950, kutu(6,6,12,12), kutu(9.8,9.8,4.4,4.4,.9), *[cizgi(a,b) for t in (9.4,14.6) for a,b in (((t,2.8),(t,5.6)),((t,18.4),(t,21.2)),((2.8,t),(5.6,t)),((18.4,t),(21.2,t)))])
ekle(0xE946, daire(12,12,8.8), cizgi((12,11.4),(12,16.6)), nokta(12,7.8,1.1))
ekle(0xE943, cizgi((8,6),(2.8,12),(8,18)), cizgi((16,6),(21.2,12),(16,18)), cizgi((13.6,4.6),(10.4,19.4)))
ekle(0xE916, daire(12,13.4,7.6), cizgi((9.8,2.8),(14.2,2.8)), cizgi((12,9),(12,13.4),(14.8,15.2)), cizgi((18.4,5.6),(19.8,7)))
ekle(0xE8FC, *[daire(x,y,3) for x in (7.4,16.6) for y in (7.4,16.6)])
ekle(0xE8D2, cizgi((5,7.4),(5,5),(19,5),(19,7.4)), cizgi((12,5),(12,19.4)), cizgi((9,19.4),(15,19.4)))
ekle(0xE8BD, ('k', yay(6.5,7,2.8,180,270,6)+yay(17.5,7,2.8,270,360,6)+yay(17.5,13.6,2.8,0,90,6)+[(11.6,16.4),(7,20.4),(7,16.4)]+yay(6.5,13.6,2.8,90,180,6)+[(3.7,7)]), cizgi((8,8.6),(16,8.6)), cizgi((8,12),(13,12)))
ekle(0xE8A7, cizgi((10,5),(5.4,5),(4,6.4),(4,18.6),(5.4,20),(17.6,20),(19,18.6),(19,14)), cizgi((14,4),(20,4),(20,10)), cizgi((19.8,4.2),(11.4,12.6)))
ekle(0xE8A5, ('k', [(6.2,3),(13.6,3),(19,8.4),(19,19.6),(17.8,21),(6.2,21),(5,19.6),(5,4.4),(6.2,3)]), cizgi((13.4,3.4),(13.4,8.6),(18.6,8.6)), cizgi((8.6,13),(15.4,13)), cizgi((8.6,16.8),(13,16.8)))
ekle(0xE84A, kapali((12,3.4),(20,11.6),(15.6,11.6),(15.6,16),(8.4,16),(8.4,11.6),(4,11.6)), cizgi((8.4,20),(15.6,20)))
ekle(0xE823, daire(12,12,8.8), cizgi((12,6.8),(12,12),(15.8,14.2)))
ekle(0xE7FC, ('k', yay(7.4,12.6,5,100,262,16)+yay(16.6,12.6,5,278,440,16)+[(14.6,15.8),(9.4,15.8),(6.6,17.5)]), cizgi((7.6,10.4),(7.6,14)), cizgi((5.8,12.2),(9.4,12.2)), nokta(15.2,13.4,1), nokta(17.6,10.8,1))
ekle(0xE7F6, cizgi((4,16),*yay(12,12.4,8,180,360,32),(20,16)), kutu(3.4,13.6,4.4,6.8,1.6), kutu(16.2,13.6,4.4,6.8,1.6))
ekle(0xE7BE, kapali((12,4.6),(22,9.4),(12,14.2),(2,9.4)), cizgi((6.2,11.8),(6.2,16.4),(9,18.6),(12,19.2),(15,18.6),(17.8,16.4),(17.8,11.8)), cizgi((21.4,9.8),(21.4,15)))
ekle(0xE7B3, ('k', yay(12,18.2,11,-147,-33,24)+yay(12,5.8,11,33,147,24)), daire(12,12,2.9))
ekle(0xE787, kutu(3.5,5,17,15.5), cizgi((3.8,9.8),(20.2,9.8)), cizgi((8,3),(8,6.4)), cizgi((16,3),(16,6.4)), nokta(8.2,13.6,1), nokta(12,13.6,1), nokta(15.8,13.6,1), nokta(8.2,17,1))
ekle(0xE77F, kutu(5,4.6,14,16.4), kutu(8.8,2.8,6.4,3.8,1.2), cizgi((8.8,11.4),(15.2,11.4)), cizgi((8.8,15.4),(13,15.4)))
ekle(0xE77B, daire(12,8,4.2), ('k', yay(12,21.4,8,-172,-8,24)+[(19.9,20.3),(4.1,20.3)]))
ekle(0xE777, cizgi(*yay(12,12,7.8,-30,250,36)), cizgi((3.6,5.4),(9.2,4.4),(9.6,9.8)))
ekle(0xE72C, cizgi(*yay(12,12,7.8,20,300,36)), cizgi((14,1.8),(16.2,5.2),(12.8,7.6)))
ekle(0xE774, daire(12,12,8.8), cizgi((3.4,12),(20.6,12)), cizgi(*[(12+4*math.sin(math.pi*i/20), 12-8.7*math.cos(math.pi*i/20)) for i in range(41)]))
ekle(0xE771, kapali((13.6,12.6),(19.8,4.8),(20.6,4),(20.4,5.6),(14.8,14)), ('k', [(12.4,12.2),(9.6,12.6),(7.8,14.6),(7,18),(4,19.6),(9,20.6),(13,19.4),(15,16.6),(14.8,14.2),(12.4,12.2)]))
ekle(0xE753, bulut())
ekle(0xE74E, ('k', [(4,5.2),(5.2,4),(16,4),(20,8),(20,18.8),(18.8,20),(5.2,20),(4,18.8),(4,5.2)]), cizgi((8,4.4),(8,8.6),(15,8.6),(15,4.4)), cizgi((7.6,19.6),(7.6,13.4),(16.4,13.4),(16.4,19.6)))
ekle(0xE74B, cizgi((12,4),(12,20)), cizgi((5.8,13.8),(12,20),(18.2,13.8)))
ekle(0xE74A, cizgi((12,20),(12,4)), cizgi((5.8,10.2),(12,4),(18.2,10.2)))
ekle(0xE72A, cizgi((4,12),(20,12)), cizgi((13.8,5.8),(20,12),(13.8,18.2)))
ekle(0xE72B, cizgi((20,12),(4,12)), cizgi((10.2,5.8),(4,12),(10.2,18.2)))
ekle(0xE738, cizgi((5,12),(19,12)))
ekle(0xE710, cizgi((5,12),(19,12)), cizgi((12,5),(12,19)))
ekle(0xE734, yildiz(12,12.8,9.2))
ekle(0xE71D, *[nokta(4.6,y,1.2) for y in (6,12,18)], *[cizgi((9,y),(20,y)) for y in (6,12,18)])
ekle(0xE71B, cizgi((10,7.4),(12.6,4.8),*yay(15.8,8,3.9,-120,45,14),(16.2,14)), cizgi((14,16.6),(11.4,19.2),*yay(8.2,16,3.9,60,225,14),(7.8,10)), cizgi((9.4,14.6),(14.6,9.4)))
dis = [(12 + r*math.cos(math.radians(45*k+a)), 12 + r*math.sin(math.radians(45*k+a))) for k in range(8) for a, r in ((-15,6.9),(-9.5,9.2),(9.5,9.2),(15,6.9))]
ekle(0xE713, kapali(*dis), daire(12,12,2.9))
ekle(0xE708, ('k', yay(12,12,8.6,-60,200,40)[::1]+yay(8.2,7.2,7.6,130,2,30)[0:0]+[(3.9,9.1),(7,10.6),(10.6,10.2),(13.6,8),(15,5.8),(16.3,4.55)]))
ekle(0xE702, cizgi((6.6,7.6),(17,16.4),(12,21),(12,3),(17,7.6),(6.6,16.4)))
ekle(0xE701, nokta(12,18.6,1.5), *[cizgi(*yay(12,18.6,r,-135,-45)) for r in (5.2,9.4,13.6)])
# Yeni özelliklerin simgeleri
ekle(0xE80F, kapali((3.6,11.4),(12,3.8),(20.4,11.4),(18.4,11.4),(18.4,20.2),(5.6,20.2),(5.6,11.4)), cizgi((10,20),(10,14.6),(14,14.6),(14,20)))
ekle(0xE718, kapali((9,3.4),(15,3.4),(14.4,9.4),(18,13.6),(6,13.6),(9.6,9.4)), cizgi((12,13.8),(12,20.8)))
ekle(0xE70F, kapali((4,20),(5,15.6),(16,4.6),(17.6,4.6),(19.4,6.4),(19.4,8),(8.4,19)), cizgi((14,6.8),(17.2,10)))
ekle(0xE736, cizgi((12,6.6),(12,20)), ('k', [(12,6.6),(9,4.8),(3,4.4),(3,18),(9,18.4),(12,20),(15,18.4),(21,18),(21,4.4),(15,4.8),(12,6.6)]))
ekle(0xE76E, daire(12,12,8.8), nokta(9,9.8,1.15), nokta(15,9.8,1.15), cizgi(*yay(12,12.4,4.4,20,160,20)))
ekle(0xE7AD, cizgi((3.5,18),(20.5,18)), cizgi(*yay(12,18,6.4,180,360,24)), cizgi((12,5.4),(12,8)), cizgi((4,9.4),(5.8,11.2)), cizgi((20,9.4),(18.2,11.2)))
ekle(0xE8FD, kutu(3,4,4.4,16,1.6), kutu(9.8,4,4.4,10,1.6), kutu(16.6,4,4.4,13,1.6))
ekle(0xE95E, ('k', [(12,20)]+yay(7.8,9,4.6,150,335,20)+yay(16.2,9,4.6,205,390,20)+[(12,20)]), cizgi((3.6,13),(8.4,13),(10,10.4),(12.6,15.6),(14,13),(17,13)))
ekle(0xEA80, ('k', yay(12,9.6,6.2,140,400,30)+[(15,15.6),(15,17.4),(9,17.4),(9,15.6)]+[yay(12,9.6,6.2,140,400,30)[0]]), cizgi((10,20.6),(14,20.6)))
ekle(0xE7B8, cizgi((3,18.6),(9.4,9.4),(13,14.6),(15.4,11.4),(21,18.6),(3,18.6)), daire(16.6,6.6,1.8))
ekle(0xE81C, cizgi(*yay(12,12,8.4,-150,140,36)), cizgi((3.4,3.6),(4.4,8.2),(9,7.4)), cizgi((12,7.4),(12,12),(15.2,14)))
ekle(0xE8F1, cizgi((5,4),(5,20)), cizgi((9.4,4),(9.4,20)), cizgi((13.4,4.6),(18.6,19.6)))
ekle(0xE9F5, daire(12,12,2.6), cizgi((12,3),(12,6)), cizgi((12,18),(12,21)), cizgi((3,12),(6,12)), cizgi((18,12),(21,12)), daire(12,12,6.4))
ekle(0xE8B9, kutu(3,4.5,18,15), daire(8.4,9.6,1.7), cizgi((3.6,17.4),(9.6,12.4),(13,15.4),(16,12.6),(20.4,16.6)))
ekle(0xE7ED, damla(8,15,4), damla(16.8,11,3), damla(17,19.4,1.7))
ekle(0xE8C9, cizgi((5,6),(19,6)), cizgi((5,10.6),(14,10.6)), cizgi((5,15.2),(17,15.2)), cizgi((5,19.8),(11,19.8)))

def govdeler(parcalar):
    kapaliler = [Polygon(p).buffer(0) for t, p in parcalar if t == 'k']
    cizgiler = [LineString(p).buffer(K, 8) for t, p in parcalar if t in 'kc']
    noktalar = [p for t, p in parcalar if t == 'd']
    bos = unary_union(cizgiler + noktalar + [p for t, p in parcalar if t == 'g'])
    dis = [LineString(p).buffer(K, 8) for t, p in parcalar if t == 'k']
    if not kapaliler: return bos, unary_union([LineString(p).buffer(K*1.45, 8) for t, p in parcalar if t == 'c'] + noktalar)
    # Dolu biçimde büyük şekil dolar, içindeki ayrıntılar boşluk olarak kalır.
    alan = unary_union(kapaliler + dis)
    buyuk = max(kapaliler, key=lambda a: a.area)
    ic = [LineString(p).buffer(K*.85, 8) for t, p in parcalar if t == 'c' and LineString(p).within(buyuk.buffer(.6))] + [p for p in noktalar if p.within(buyuk)]
    ic += [k.boundary.buffer(K*.75, 8) for k in kapaliler if k is not buyuk and k.within(buyuk.buffer(-.3))]
    dista = [LineString(p).buffer(K, 8) for t, p in parcalar if t == 'c' and not LineString(p).within(buyuk.buffer(.6))] + [p for p in noktalar if not p.within(buyuk)]
    return bos, unary_union([alan.difference(unary_union(ic)) if ic else alan] + dista)

def ciz(g, kalem):
    for p in (g.geoms if isinstance(g, MultiPolygon) else [g]):
        p = orient(p.simplify(0.012), -1)
        for h in [p.exterior, *p.interiors]:
            # Y ekseni yazı tipinde yukarı doğrudur; ayna dönüş yönünü de çevirdiği için noktalar tersten okunur.
            n = [(round(x*40), round((24-y)*40)) for x, y in list(h.coords)[:-1]][::-1]
            kalem.moveTo(n[0])
            for q in n[1:]: kalem.lineTo(q)
            kalem.closePath()

adlar, harita, cizimler, svg = ['.notdef'], {}, {'.notdef': TTGlyphPen(None).glyph()}, []
for i, (kod, p) in enumerate(sorted(S.items())):
    for ek, g, k in zip(('', '.dolu'), govdeler(p), (kod, 0xF0000 + kod)):
        ad = f'u{kod:04X}{ek}'
        kalem = TTGlyphPen(None); ciz(g, kalem)
        adlar.append(ad); harita[k] = ad; cizimler[ad] = kalem.glyph()
        x, y = (i % 12) * 60 + (28 if ek else 0), i // 12 * 34
        d = ' '.join('M' + 'L'.join(f'{a:.2f},{b:.2f}' for a, b in h.coords) + 'Z' for q in (g.geoms if isinstance(g, MultiPolygon) else [g]) for h in [q.exterior, *q.interiors])
        svg.append(f'<path transform="translate({x+2},{y+2})" fill-rule="evenodd" d="{d}"/>')

f = FontBuilder(960, isTTF=True)
f.setupGlyphOrder(adlar)
f.setupCharacterMap(harita)
f.setupGlyf(cizimler)
f.setupHorizontalMetrics({a: (960, 0) for a in adlar})
f.setupHorizontalHeader(ascent=960, descent=0)
f.setupNameTable({'familyName': 'Tidebar Simge', 'styleName': 'Regular'})
f.setupOS2(sTypoAscender=960, sTypoDescender=0, usWinAscent=960, usWinDescent=0)
f.setupPost()
f.font['head'].created = f.font['head'].modified = 3849984000  # Aynı girdi aynı dosyayı versin.
f.font.recalcTimestamp = False
f.save(sys.argv[1])
if len(sys.argv) > 2:
    b = (len(S) + 11) // 12 * 34
    open(sys.argv[2], 'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 720 {b}" width="1440"><rect width="720" height="{b}" fill="#0A1F2E"/><g fill="#EAF6F5">{"".join(svg)}</g></svg>')
print(len(S), 'simge')
