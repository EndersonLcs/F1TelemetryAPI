import { Injectable, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { LapTime } from '../models/lap-time';

export type SignalrConnectionState = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

@Injectable({
  providedIn: 'root',
})
export class SignalrService {
  private hubConnection: signalR.HubConnection | undefined;

  private readonly lapTimeSubject = new Subject<LapTime>();
  public readonly lapTime$ = this.lapTimeSubject.asObservable();

  public readonly connectionState = signal<SignalrConnectionState>('disconnected');

  public startConnection = (hubUrl: string = API_CONFIG.hubUrl): void => {
    if (
      this.hubConnection &&
      (this.hubConnection.state === signalR.HubConnectionState.Connected ||
        this.hubConnection.state === signalR.HubConnectionState.Connecting)
    ) {
      return;
    }

    this.connectionState.set('connecting');

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect()
      .build();

    this.hubConnection.onreconnecting(() => this.connectionState.set('reconnecting'));
    this.hubConnection.onreconnected(() => this.connectionState.set('connected'));
    this.hubConnection.onclose(() => this.connectionState.set('disconnected'));

    this.addReceiveLapListener();

    this.hubConnection
      .start()
      .then(() => {
        this.connectionState.set('connected');
        console.log('🟢 Conectado ao Pit Wall (SignalR)!');
      })
      .catch((err) => {
        this.connectionState.set('disconnected');
        console.error('🔴 Erro ao conectar com o SignalR: ', err);
      });
  };

  public stopConnection = (): Promise<void> => {
    if (!this.hubConnection) {
      return Promise.resolve();
    }
    return this.hubConnection.stop().finally(() => this.connectionState.set('disconnected'));
  };

  public joinSession = (sessionKey: number): Promise<void> => {
    if (!this.hubConnection || this.hubConnection.state !== signalR.HubConnectionState.Connected) {
      return Promise.resolve();
    }
    return this.hubConnection.invoke('JoinSession', sessionKey);
  };

  public leaveSession = (sessionKey: number): Promise<void> => {
    if (!this.hubConnection || this.hubConnection.state !== signalR.HubConnectionState.Connected) {
      return Promise.resolve();
    }
    return this.hubConnection.invoke('LeaveSession', sessionKey);
  };

  private addReceiveLapListener = (): void => {
    if (this.hubConnection) {
      this.hubConnection.on('ReceiveNewLap', (data: LapTime) => {
        this.lapTimeSubject.next(data);
      });
    }
  };
}
