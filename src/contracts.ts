export interface Point {x:number;z:number}
export interface Enemy {i:number;hp:number;max:number;phase:number;windup:number}
export interface GameState {w:number;position:Point;planted:boolean;tree:number;water:number;enemy:Enemy|null}
export interface World {sky:string;ground:string}
export interface Zone extends Point {name:string;height:number}
export interface GameData {worlds:World[];zones:Zone[];sites:Record<string,Point&{radius:number}>}
export interface CoreEngine {available(state:GameState,index:number):boolean;stage(state:GameState):string}
export interface PlayerMotion {dx:number;dz:number;moving:boolean;dt:number;running:boolean}
export interface ScenePort {draw(s:GameState,dt:number,moving:boolean,attacking:boolean,motion?:PlayerMotion):void;float(x:number,z:number,text:string,color:string):void;drop(x:number,z:number,from?:Point):void;pick(x:number,y:number):Point;pickSite(x:number,y:number):string|null;resize():void}
export const WIDTH=1920,HEIGHT=1080,UNIT=62;
export function project(p:Point){return {x:(p.x-p.z)*.87*UNIT,y:(p.x+p.z)*.42*UNIT}}
export function unproject(x:number,y:number):Point{const a=x/(.87*UNIT),b=y/(.42*UNIT);return{x:(a+b)/2,z:(b-a)/2}}
export function treeStage(h:number){return h<.1?{key:'seed',height:.45}:h<.5?{key:'sprout',height:.9}:h<5?{key:'sapling',height:1.8+h*.24}:h<55?{key:'mature',height:3.2+Math.log1p(h)*.7}:{key:'ancient',height:Math.min(13,5+Math.log1p(h))}}
